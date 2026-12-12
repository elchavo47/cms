<section class="orbit-panel orbit-panel-wide">
  <div class="orbit-panel-head"><div><span class="eyebrow">OPERATIONS</span><h2>Player control</h2></div><span class="orbit-badge">LIVE DATA</span></div>
  <form method="get" class="orbit-form orbit-search"><input name="q" value="<?php echo htmlspecialchars($search, ENT_QUOTES, 'UTF-8'); ?>" placeholder="Search pilot or username"><button class="orbit-btn" type="submit">SEARCH</button></form>
  <div class="orbit-table-wrap"><table class="orbit-table"><thead><tr><th>PILOT</th><th>ACCOUNT</th><th>COMPANY</th><th>ONLINE</th><th>ACTIONS</th></tr></thead><tbody>
  <?php while ($row = $playerRows->fetch_assoc()) { $isOnline = Socket::Get('IsOnline', ['UserId' => (int)$row['userId'], 'Return' => false]); $grantableShips->data_seek(0); ?>
    <tr>
      <td><strong><?php echo htmlspecialchars($row['pilotName'], ENT_QUOTES, 'UTF-8'); ?></strong><small>#<?php echo (int)$row['userId']; ?></small></td>
      <td><?php echo htmlspecialchars($row['username'], ENT_QUOTES, 'UTF-8'); ?></td>
      <td><?php echo $row['factionId'] == 1 ? 'MMO' : ($row['factionId'] == 2 ? 'EIC' : ($row['factionId'] == 3 ? 'VRU' : '-')); ?></td>
      <td><span class="orbit-online <?php echo $isOnline ? 'on' : ''; ?>"><?php echo $isOnline ? 'ONLINE' : 'OFFLINE'; ?></span></td>
      <td>
        <details class="admin-player-menu">
          <summary>MANAGE</summary>
          <div class="admin-player-tools">
            <form method="post" class="admin-tool-form">
              <strong>Grant currency</strong>
              <input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>">
              <input type="hidden" name="admin_action" value="grant_currency">
              <input type="hidden" name="playerId" value="<?php echo (int)$row['userId']; ?>">
              <div class="admin-tool-fields"><select name="currency"><option value="uridium">Uridium</option><option value="credits">Credits</option></select><input type="number" name="amount" min="1" max="1000000000" placeholder="Amount" required></div>
              <button class="orbit-mini-btn" type="submit">GRANT</button>
            </form>
            <form method="post" class="admin-tool-form">
              <strong>Grant equipment</strong>
              <input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>">
              <input type="hidden" name="admin_action" value="grant_equipment">
              <input type="hidden" name="playerId" value="<?php echo (int)$row['userId']; ?>">
              <select name="shipId"><option value="0">No ship</option><?php foreach ($grantableShips as $grantShip) { ?><option value="<?php echo (int)$grantShip['shipID']; ?>"><?php echo htmlspecialchars($grantShip['name'], ENT_QUOTES, 'UTF-8'); ?> (#<?php echo (int)$grantShip['shipID']; ?>)</option><?php } ?></select>
              <label><input type="checkbox" name="apis"><span>Apis</span></label>
              <label><input type="checkbox" name="zeus"><span>Zeus</span></label>
              <label><input type="checkbox" name="pet"><span>P.E.T.</span></label>
              <button class="orbit-mini-btn" type="submit">GRANT EQUIPMENT</button>
            </form>
            <form method="post" class="admin-tool-form">
              <strong>Fill both configurations</strong>
              <input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>">
              <input type="hidden" name="admin_action" value="grant_loadout">
              <input type="hidden" name="playerId" value="<?php echo (int)$row['userId']; ?>">
              <div class="admin-tool-fields"><select name="loadoutType"><option value="lf3">LF-3 laser</option><option value="lf4">LF-4 laser</option><option value="bo2">BO-2 shield</option><option value="g3n">G3N speed generator</option></select><input type="number" name="count" min="1" max="20" value="1" aria-label="Number of items"></div>
              <button class="orbit-mini-btn" type="submit">ADD TO LOADOUT</button>
            </form>
            <div class="admin-tool-actions">
              <form method="post"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="ban_player"><input type="hidden" name="playerId" value="<?php echo (int)$row['userId']; ?>"><input type="hidden" name="banType" value="game"><input type="hidden" name="minutes" value="60"><input type="hidden" name="reason" value="Admin panel action"><button class="orbit-mini-btn danger" type="submit">BAN 1H</button></form>
              <form method="post"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="unban_player"><input type="hidden" name="playerId" value="<?php echo (int)$row['userId']; ?>"><button class="orbit-mini-btn" type="submit">UNBAN</button></form>
              <form method="post"><input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($csrfToken, ENT_QUOTES, 'UTF-8'); ?>"><input type="hidden" name="admin_action" value="grant_admin"><input type="hidden" name="playerId" value="<?php echo (int)$row['userId']; ?>"><input type="hidden" name="role" value="moderator"><button class="orbit-mini-btn" type="submit">STAFF</button></form>
            </div>
          </div>
        </details>
      </td>
    </tr>
  <?php } ?></tbody></table></div>
</section>
