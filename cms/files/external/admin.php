<?php
if (!Functions::IsAdmin()) {
  http_response_code(403);
  require_once(EXTERNALS . 'error.php');
  return;
}

$notice = '';
if ($_SERVER['REQUEST_METHOD'] === 'POST') {
  if (!Functions::VerifyCsrfToken($_POST['csrf_token'] ?? '')) {
    $notice = 'Security token expired. Refresh the page and try again.';
  }
  $action = $_POST['admin_action'] ?? '';
  if ($notice === '' && $action === 'announcement') {
    $title = trim($_POST['title'] ?? '');
    $body = trim($_POST['body'] ?? '');
    $level = in_array($_POST['level'] ?? 'info', ['info', 'success', 'warning', 'danger'], true) ? $_POST['level'] : 'info';
    if ($title !== '' && $body !== '') {
      $statement = $mysqli->prepare('INSERT INTO server_announcements (title, body, level, active, createdBy) VALUES (?, ?, ?, 1, ?)');
      $statement->bind_param('sssi', $title, $body, $level, $player['userId']);
      $notice = $statement->execute() ? 'Announcement published.' : 'Announcement could not be published.';
    }
  } elseif ($notice === '' && $action === 'ship_listing') {
    $shipId = (int)($_POST['shipId'] ?? 0);
    $price = max(0, (int)($_POST['price'] ?? 0));
    $priceType = ($_POST['priceType'] ?? 'uridium') === 'credits' ? 'credits' : 'uridium';
    $featured = isset($_POST['featured']) ? 1 : 0;
    if ($shipId > 0 && $price > 0) {
      $statement = $mysqli->prepare('INSERT INTO server_ship_shop (shipID, price, priceType, active, featured) VALUES (?, ?, ?, 1, ?) ON DUPLICATE KEY UPDATE price = VALUES(price), priceType = VALUES(priceType), active = 1, featured = VALUES(featured)');
      $statement->bind_param('iisi', $shipId, $price, $priceType, $featured);
      $notice = $statement->execute() ? 'Ship listing saved.' : 'Ship listing could not be saved.';
    }
  } elseif ($notice === '' && $action === 'archive_announcement') {
    $id = (int)($_POST['id'] ?? 0);
    $statement = $mysqli->prepare('UPDATE server_announcements SET active = 0 WHERE id = ?');
    $statement->bind_param('i', $id);
    $notice = $statement->execute() ? 'Announcement archived.' : 'Announcement could not be archived.';
  } elseif ($notice === '' && $action === 'disable_ship') {
    $shipId = (int)($_POST['shipId'] ?? 0);
    $statement = $mysqli->prepare('UPDATE server_ship_shop SET active = 0 WHERE shipID = ?');
    $statement->bind_param('i', $shipId);
    $notice = $statement->execute() ? 'Ship removed from shop.' : 'Ship could not be removed.';
  } elseif ($notice === '' && $action === 'grant_currency') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $currency = ($_POST['currency'] ?? '') === 'credits' ? 'credits' : 'uridium';
    $rawAmount = $_POST['amount'] ?? '';
    $amount = filter_var($rawAmount, FILTER_VALIDATE_INT, ['options' => ['min_range' => 1, 'max_range' => 1000000000]]);
    if ($targetId > 0 && $targetId !== (int)$player['userId'] && $amount !== false) {
      $mysqli->begin_transaction();
      try {
        $statement = $mysqli->prepare('SELECT data FROM player_accounts WHERE userId = ? FOR UPDATE');
        $statement->bind_param('i', $targetId);
        $statement->execute();
        $account = $statement->get_result()->fetch_assoc();
        $accountData = $account ? json_decode($account['data']) : null;
        if (!$accountData || !isset($accountData->$currency) || !is_numeric($accountData->$currency)) {
          throw new RuntimeException('Player account data is missing or invalid.');
        }
        $accountData->$currency = min(9000000000000000, (int)$accountData->$currency + $amount);
        $encodedData = json_encode($accountData, JSON_UNESCAPED_UNICODE);
        $update = $mysqli->prepare('UPDATE player_accounts SET data = ? WHERE userId = ?');
        $update->bind_param('si', $encodedData, $targetId);
        if (!$update->execute()) {
          throw new RuntimeException('Currency update failed.');
        }
        $mysqli->commit();
        $notice = number_format($amount).' '.strtoupper($currency).' granted to player #'.$targetId.'.';
        Socket::Send('BuyItem', ['UserId' => $targetId, 'ItemType' => 'currency', 'DataType' => $currency === 'uridium' ? 0 : 1, 'Amount' => -$amount]);
      } catch (Throwable $error) {
        $mysqli->rollback();
        $notice = 'Currency could not be granted: '.$error->getMessage();
      }
    } else {
      $notice = 'Choose a valid player and an amount between 1 and 1,000,000,000.';
    }
  } elseif ($notice === '' && $action === 'grant_equipment') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $grantShipId = (int)($_POST['shipId'] ?? 0);
    $grantApis = isset($_POST['apis']);
    $grantZeus = isset($_POST['zeus']);
    $grantPet = isset($_POST['pet']);
    if ($targetId > 0 && $targetId !== (int)$player['userId'] && ($grantShipId > 0 || $grantApis || $grantZeus || $grantPet)) {
      $mysqli->begin_transaction();
      try {
        $statement = $mysqli->prepare('SELECT items FROM player_equipment WHERE userId = ? FOR UPDATE');
        $statement->bind_param('i', $targetId);
        $statement->execute();
        $equipmentRow = $statement->get_result()->fetch_assoc();
        $equipmentItems = $equipmentRow ? json_decode($equipmentRow['items']) : null;
        if (!$equipmentItems) {
          throw new RuntimeException('Player equipment data is missing or invalid.');
        }
        if (!isset($equipmentItems->ships) || !is_array($equipmentItems->ships)) {
          $equipmentItems->ships = [];
        }
        if ($grantShipId > 0) {
          $shipCheck = $mysqli->prepare('SELECT shipID FROM server_ships WHERE shipID = ? AND baseShipId > 0 LIMIT 1');
          $shipCheck->bind_param('i', $grantShipId);
          $shipCheck->execute();
          if (!$shipCheck->get_result()->fetch_assoc()) {
            throw new RuntimeException('Selected ship is not a grantable player ship.');
          }
          if (!in_array($grantShipId, array_map('intval', $equipmentItems->ships), true)) {
            $equipmentItems->ships[] = $grantShipId;
          }
        }
        if ($grantApis) $equipmentItems->apis = true;
        if ($grantZeus) $equipmentItems->zeus = true;
        if ($grantPet) $equipmentItems->pet = true;
        $encodedItems = json_encode($equipmentItems, JSON_UNESCAPED_UNICODE);
        $update = $mysqli->prepare('UPDATE player_equipment SET items = ? WHERE userId = ?');
        $update->bind_param('si', $encodedItems, $targetId);
        if (!$update->execute()) {
          throw new RuntimeException('Equipment update failed.');
        }
        $mysqli->commit();
        $notice = 'Equipment updated for player #'.$targetId.'. Ask them to re-enter the game to refresh their hangar.';
        Socket::Send('BuyItem', ['UserId' => $targetId, 'ItemType' => 'drones', 'DataType' => 0, 'Amount' => 0]);
      } catch (Throwable $error) {
        $mysqli->rollback();
        $notice = 'Equipment could not be granted: '.$error->getMessage();
      }
    } else {
      $notice = 'Choose a player and at least one equipment reward.';
    }
  } elseif ($notice === '' && $action === 'grant_loadout') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $loadoutType = $_POST['loadoutType'] ?? '';
    $rawCount = $_POST['count'] ?? '';
    $count = filter_var($rawCount, FILTER_VALIDATE_INT, ['options' => ['min_range' => 1, 'max_range' => 20]]);
    $loadoutItems = [
      'lf3' => ['columns' => ['config1_lasers', 'config2_lasers'], 'capacity' => 'lasers', 'itemId' => 0],
      'lf4' => ['columns' => ['config1_lasers', 'config2_lasers'], 'capacity' => 'lasers', 'itemId' => 140],
      'bo2' => ['columns' => ['config1_generators', 'config2_generators'], 'capacity' => 'generators', 'itemId' => 40],
      'g3n' => ['columns' => ['config1_generators', 'config2_generators'], 'capacity' => 'generators', 'itemId' => 100]
    ];
    if ($targetId > 0 && $targetId !== (int)$player['userId'] && $count !== false && isset($loadoutItems[$loadoutType])) {
      $loadout = $loadoutItems[$loadoutType];
      $mysqli->begin_transaction();
      try {
        $shipQuery = $mysqli->prepare('SELECT s.lasers, s.generators FROM player_accounts p INNER JOIN server_ships s ON s.shipID = p.shipId WHERE p.userId = ? FOR UPDATE');
        $shipQuery->bind_param('i', $targetId);
        $shipQuery->execute();
        $capacity = $shipQuery->get_result()->fetch_assoc();
        $equipmentQuery = $mysqli->prepare('SELECT config1_lasers, config2_lasers, config1_generators, config2_generators FROM player_equipment WHERE userId = ? FOR UPDATE');
        $equipmentQuery->bind_param('i', $targetId);
        $equipmentQuery->execute();
        $loadoutRow = $equipmentQuery->get_result()->fetch_assoc();
        if (!$capacity || !$loadoutRow) {
          throw new RuntimeException('Player ship or equipment row is missing.');
        }
        $limit = max(0, (int)$capacity[$loadout['capacity']]);
        $configArrays = [];
        foreach ($loadout['columns'] as $column) {
          $decoded = json_decode($loadoutRow[$column], true);
          if (!is_array($decoded)) throw new RuntimeException('Player configuration is invalid.');
          $configArrays[$column] = array_slice(array_values(array_map('intval', $decoded)), 0, $limit);
          $addCount = min((int)$count, max(0, $limit - count($configArrays[$column])));
          for ($i = 0; $i < $addCount; $i++) $configArrays[$column][] = $loadout['itemId'];
        }
        $firstColumn = $loadout['columns'][0];
        $secondColumn = $loadout['columns'][1];
        $firstJson = json_encode($configArrays[$firstColumn]);
        $secondJson = json_encode($configArrays[$secondColumn]);
        $update = $mysqli->prepare('UPDATE player_equipment SET '.$firstColumn.' = ?, '.$secondColumn.' = ? WHERE userId = ?');
        $update->bind_param('ssi', $firstJson, $secondJson, $targetId);
        if (!$update->execute()) throw new RuntimeException('Loadout update failed.');
        $mysqli->commit();
        $notice = strtoupper($loadoutType).' added to both configurations where slots were available. Player #'.$targetId.' must re-enter to refresh the loadout.';
      } catch (Throwable $error) {
        $mysqli->rollback();
        $notice = 'Loadout could not be granted: '.$error->getMessage();
      }
    } else {
      $notice = 'Choose a player, item and a count between 1 and 20.';
    }
  } elseif ($notice === '' && $action === 'ban_player') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $typeId = ($_POST['banType'] ?? 'game') === 'chat' ? 0 : 1;
    $minutes = max(1, min(525600, (int)($_POST['minutes'] ?? 60)));
    $reason = trim($_POST['reason'] ?? 'Administrative action');
    $endDate = date('Y-m-d H:i:s', time() + ($minutes * 60));
    if ($targetId > 0 && $targetId !== (int)$player['userId']) {
      $statement = $mysqli->prepare('INSERT INTO server_bans (userId, modId, reason, typeId, ended, end_date) VALUES (?, ?, ?, ?, 0, ?)');
      $statement->bind_param('iisis', $targetId, $player['userId'], $reason, $typeId, $endDate);
      $notice = $statement->execute() ? 'Player restriction applied.' : 'Player restriction failed.';
      if ($notice === 'Player restriction applied.' && $typeId === 1) {
        Socket::Send('KickPlayer', ['UserId' => $targetId, 'Reason' => $reason]);
      }
    }
  } elseif ($notice === '' && $action === 'unban_player') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $statement = $mysqli->prepare('UPDATE server_bans SET ended = 1 WHERE userId = ? AND ended = 0');
    $statement->bind_param('i', $targetId);
    $notice = $statement->execute() ? 'Player restrictions cleared.' : 'Could not clear restrictions.';
  } elseif ($notice === '' && $action === 'grant_admin') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $role = in_array($_POST['role'] ?? 'moderator', ['moderator', 'admin', 'owner'], true) ? $_POST['role'] : 'moderator';
    $statement = $mysqli->prepare("INSERT INTO server_admins (userId, role) VALUES (?, ?) ON DUPLICATE KEY UPDATE role = VALUES(role)");
    $statement->bind_param('is', $targetId, $role);
    $notice = $statement->execute() ? 'Staff role saved.' : 'Staff role could not be saved.';
  } elseif ($notice === '' && $action === 'revoke_admin') {
    $targetId = (int)($_POST['playerId'] ?? 0);
    $statement = $mysqli->prepare('DELETE FROM server_admins WHERE userId = ? AND userId != ?');
    $statement->bind_param('ii', $targetId, $player['userId']);
    $notice = $statement->execute() ? 'Staff role revoked.' : 'Staff role could not be revoked.';
  }
}

$stats = ['players' => 0, 'clans' => 0, 'ships' => 0, 'announcements' => 0, 'online' => (int)Socket::Get('OnlineCount', ['Return' => 0])];
foreach (['players' => 'player_accounts', 'clans' => 'server_clans', 'ships' => 'server_ships'] as $key => $table) {
  $stats[$key] = (int)$mysqli->query('SELECT COUNT(*) AS total FROM '.$table)->fetch_assoc()['total'];
}
$announcementTable = $mysqli->query("SHOW TABLES LIKE 'server_announcements'");
if ($announcementTable && $announcementTable->num_rows > 0) {
  $stats['announcements'] = (int)$mysqli->query('SELECT COUNT(*) AS total FROM server_announcements WHERE active = 1')->fetch_assoc()['total'];
}
$ships = $mysqli->query('SELECT shipID, name FROM server_ships WHERE baseShipId > 0 ORDER BY name ASC');
$grantableShips = $mysqli->query('SELECT shipID, name FROM server_ships WHERE baseShipId > 0 ORDER BY name ASC');
$listedShips = $mysqli->query("SHOW TABLES LIKE 'server_ship_shop'");
$listedShips = ($listedShips && $listedShips->num_rows > 0) ? $mysqli->query('SELECT p.shipID, p.price, p.priceType, p.featured, s.name FROM server_ship_shop p INNER JOIN server_ships s ON s.shipID = p.shipID WHERE p.active = 1 ORDER BY p.featured DESC, s.name ASC') : false;
$announcements = $mysqli->query("SHOW TABLES LIKE 'server_announcements'");
$announcements = ($announcements && $announcements->num_rows > 0) ? $mysqli->query('SELECT id, title, level, createdAt FROM server_announcements WHERE active = 1 ORDER BY createdAt DESC LIMIT 8') : false;
$csrfToken = Functions::CsrfToken();
$search = trim($_GET['q'] ?? '');
$searchLike = '%'.$mysqli->real_escape_string($search).'%';
$playerQuery = $mysqli->prepare('SELECT userId, pilotName, username, factionId, rankId, clanId FROM player_accounts WHERE pilotName LIKE ? OR username LIKE ? ORDER BY userId DESC LIMIT 25');
$playerQuery->bind_param('ss', $searchLike, $searchLike);
$playerQuery->execute();
$playerRows = $playerQuery->get_result();
?>
<div id="main" class="orbit-page"><div class="orbit-shell">
  <div class="orbit-hero"><div><span class="eyebrow">COMMAND CENTER</span><h1>Admin Control</h1><p>Economy, ships and communication in one place.</p></div><div class="orbit-status"><span></span> SYSTEM ONLINE</div></div>
  <?php if ($notice !== '') { ?><div class="orbit-alert"><?php echo htmlspecialchars($notice, ENT_QUOTES, 'UTF-8'); ?></div><?php } ?>
  <div class="orbit-stats"><?php foreach ([['players','Pilots','person'],['online','Online now','wifi'],['clans','Clans','groups'],['ships','Ships','rocket_launch'],['announcements','Live notices','campaign']] as $stat) { ?><div class="orbit-stat"><i class="material-icons"><?php echo $stat[2]; ?></i><small><?php echo $stat[1]; ?></small><strong><?php echo number_format($stats[$stat[0]]); ?></strong></div><?php } ?></div>
  <nav class="admin-shortcuts" aria-label="Admin sections"><a href="#player-control"><i class="material-icons">manage_accounts</i><span>Players</span></a><a href="#ship-inventory"><i class="material-icons">rocket_launch</i><span>Ship shop</span></a><a href="#announcements"><i class="material-icons">campaign</i><span>Announcements</span></a></nav>
  <div class="orbit-grid">
    <section id="announcements" class="orbit-panel"><div class="orbit-panel-head"><div><span class="eyebrow">COMMUNICATION</span><h2>New announcement</h2></div></div><form method="post" class="orbit-form"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="announcement"><input name="title" placeholder="Announcement title" maxlength="120" required><textarea name="body" placeholder="Message for pilots" maxlength="2000" required></textarea><div class="orbit-form-row"><select name="level"><option value="info">Info</option><option value="success">Success</option><option value="warning">Warning</option><option value="danger">Alert</option></select><button class="orbit-btn" type="submit">PUBLISH</button></div></form><?php if ($announcements) { ?><div class="orbit-list"><?php while ($announcement = $announcements->fetch_assoc()) { ?><div class="orbit-list-row"><span><b><?php echo htmlspecialchars($announcement['title'], ENT_QUOTES, 'UTF-8'); ?></b><small><?php echo htmlspecialchars($announcement['createdAt'], ENT_QUOTES, 'UTF-8'); ?></small></span><form method="post"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="archive_announcement"><input type="hidden" name="id" value="<?php echo (int)$announcement['id']; ?>"><button class="orbit-mini-btn" type="submit">ARCHIVE</button></form></div><?php } ?></div><?php } ?></section>
    <section id="ship-inventory" class="orbit-panel"><div class="orbit-panel-head"><div><span class="eyebrow">SHOP INVENTORY</span><h2>List a ship</h2></div></div><form method="post" class="orbit-form"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="ship_listing"><select name="shipId" required><option value="">Select ship</option><?php while ($ship = $ships->fetch_assoc()) { ?><option value="<?php echo (int)$ship['shipID']; ?>"><?php echo htmlspecialchars($ship['name'], ENT_QUOTES, 'UTF-8'); ?> (#<?php echo (int)$ship['shipID']; ?>)</option><?php } ?></select><div class="orbit-form-row"><input type="number" name="price" min="1" placeholder="Price" required><select name="priceType"><option value="uridium">Uridium</option><option value="credits">Credits</option></select></div><label class="orbit-check"><input type="checkbox" name="featured"><span>Feature on shop</span></label><button class="orbit-btn" type="submit">SAVE LISTING</button></form><?php if ($listedShips) { ?><div class="orbit-list"><?php while ($listed = $listedShips->fetch_assoc()) { ?><div class="orbit-list-row"><span><b><?php echo htmlspecialchars($listed['name'], ENT_QUOTES, 'UTF-8'); ?></b><small><?php echo number_format($listed['price']); ?> <?php echo strtoupper(substr($listed['priceType'], 0, 1)); ?></small></span><form method="post"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="disable_ship"><input type="hidden" name="shipId" value="<?php echo (int)$listed['shipID']; ?>"><button class="orbit-mini-btn" type="submit">REMOVE</button></form></div><?php } ?></div><?php } ?></section>
  </div>
  <div id="player-control"></div>
  <?php require_once(INCLUDES . 'admin_players.php'); ?>
</div></div>
