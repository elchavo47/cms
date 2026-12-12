<?php
if (!Functions::IsAdmin()) {
  http_response_code(403);
  require_once(EXTERNALS . 'error.php');
  return;
}

$notice = '';
if ($_SERVER['REQUEST_METHOD'] === 'POST') {
  $action = $_POST['admin_action'] ?? '';
  if ($action === 'announcement') {
    $title = trim($_POST['title'] ?? '');
    $body = trim($_POST['body'] ?? '');
    $level = in_array($_POST['level'] ?? 'info', ['info', 'success', 'warning', 'danger'], true) ? $_POST['level'] : 'info';
    if ($title !== '' && $body !== '') {
      $statement = $mysqli->prepare('INSERT INTO server_announcements (title, body, level, active, createdBy) VALUES (?, ?, ?, 1, ?)');
      $statement->bind_param('sssi', $title, $body, $level, $player['userId']);
      $notice = $statement->execute() ? 'Announcement published.' : 'Announcement could not be published.';
    }
  } elseif ($action === 'ship_listing') {
    $shipId = (int)($_POST['shipId'] ?? 0);
    $price = max(0, (int)($_POST['price'] ?? 0));
    $priceType = ($_POST['priceType'] ?? 'uridium') === 'credits' ? 'credits' : 'uridium';
    $featured = isset($_POST['featured']) ? 1 : 0;
    if ($shipId > 0 && $price > 0) {
      $statement = $mysqli->prepare('INSERT INTO server_ship_shop (shipID, price, priceType, active, featured) VALUES (?, ?, ?, 1, ?) ON DUPLICATE KEY UPDATE price = VALUES(price), priceType = VALUES(priceType), active = 1, featured = VALUES(featured)');
      $statement->bind_param('iisi', $shipId, $price, $priceType, $featured);
      $notice = $statement->execute() ? 'Ship listing saved.' : 'Ship listing could not be saved.';
    }
  }
}

$stats = ['players' => 0, 'clans' => 0, 'ships' => 0, 'announcements' => 0];
foreach (['players' => 'player_accounts', 'clans' => 'server_clans', 'ships' => 'server_ships'] as $key => $table) {
  $stats[$key] = (int)$mysqli->query('SELECT COUNT(*) AS total FROM '.$table)->fetch_assoc()['total'];
}
$announcementTable = $mysqli->query("SHOW TABLES LIKE 'server_announcements'");
if ($announcementTable && $announcementTable->num_rows > 0) {
  $stats['announcements'] = (int)$mysqli->query('SELECT COUNT(*) AS total FROM server_announcements WHERE active = 1')->fetch_assoc()['total'];
}
$ships = $mysqli->query('SELECT shipID, name FROM server_ships WHERE baseShipId > 0 ORDER BY name ASC');
?>
<div id="main" class="orbit-page"><div class="orbit-shell">
  <div class="orbit-hero"><div><span class="eyebrow">COMMAND CENTER</span><h1>Admin Control</h1><p>Economy, ships and communication in one place.</p></div><div class="orbit-status"><span></span> SYSTEM ONLINE</div></div>
  <?php if ($notice !== '') { ?><div class="orbit-alert"><?php echo htmlspecialchars($notice, ENT_QUOTES, 'UTF-8'); ?></div><?php } ?>
  <div class="orbit-stats"><?php foreach ([['players','Pilots','person'],['clans','Clans','groups'],['ships','Ships','rocket_launch'],['announcements','Live notices','campaign']] as $stat) { ?><div class="orbit-stat"><i class="material-icons"><?php echo $stat[2]; ?></i><small><?php echo $stat[1]; ?></small><strong><?php echo number_format($stats[$stat[0]]); ?></strong></div><?php } ?></div>
  <div class="orbit-grid">
    <section class="orbit-panel"><div class="orbit-panel-head"><div><span class="eyebrow">COMMUNICATION</span><h2>New announcement</h2></div></div><form method="post" class="orbit-form"><input type="hidden" name="admin_action" value="announcement"><input name="title" placeholder="Announcement title" maxlength="120" required><textarea name="body" placeholder="Message for pilots" maxlength="2000" required></textarea><div class="orbit-form-row"><select name="level"><option value="info">Info</option><option value="success">Success</option><option value="warning">Warning</option><option value="danger">Alert</option></select><button class="orbit-btn" type="submit">PUBLISH</button></div></form></section>
    <section class="orbit-panel"><div class="orbit-panel-head"><div><span class="eyebrow">SHOP INVENTORY</span><h2>List a ship</h2></div></div><form method="post" class="orbit-form"><input type="hidden" name="admin_action" value="ship_listing"><select name="shipId" required><option value="">Select ship</option><?php while ($ship = $ships->fetch_assoc()) { ?><option value="<?php echo (int)$ship['shipID']; ?>"><?php echo htmlspecialchars($ship['name'], ENT_QUOTES, 'UTF-8'); ?> (#<?php echo (int)$ship['shipID']; ?>)</option><?php } ?></select><div class="orbit-form-row"><input type="number" name="price" min="1" placeholder="Price" required><select name="priceType"><option value="uridium">Uridium</option><option value="credits">Credits</option></select></div><label class="orbit-check"><input type="checkbox" name="featured"><span>Feature on shop</span></label><button class="orbit-btn" type="submit">SAVE LISTING</button></form></section>
  </div>
</div></div>
