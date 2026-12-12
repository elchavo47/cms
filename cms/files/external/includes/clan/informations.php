<?php
$memberCount = (int)$mysqli->query('SELECT COUNT(*) AS total FROM player_accounts WHERE clanId = '.(int)$clan['id'])->fetch_assoc()['total'];
$leader = $mysqli->query('SELECT pilotName FROM player_accounts WHERE userId = '.(int)$clan['leaderId'])->fetch_assoc();
$recruiting = (int)$clan['recruiting'] === 1;
$company = $clan['factionId'] == 0 ? 'ALL COMPANIES' : ($clan['factionId'] == 1 ? 'MMO' : ($clan['factionId'] == 2 ? 'EIC' : 'VRU'));
?>
<div class="clan-dashboard">
  <section class="clan-cover"><div class="clan-emblem">[<?php echo htmlspecialchars($clan['tag'], ENT_QUOTES, 'UTF-8'); ?>]</div><div><span class="eyebrow">CLAN COMMAND</span><h1><?php echo htmlspecialchars($clan['name'], ENT_QUOTES, 'UTF-8'); ?></h1><p><?php echo htmlspecialchars($company, ENT_QUOTES, 'UTF-8'); ?> · Founded <?php echo date('d.m.Y', strtotime($clan['date'])); ?></p></div><div class="clan-recruit <?php echo $recruiting ? 'is-open' : ''; ?>"><?php echo $recruiting ? 'RECRUITING' : 'CLOSED'; ?></div></section>
  <div class="clan-kpis"><div><small>RANK</small><strong>#<?php echo (int)$clan['rank']; ?></strong></div><div><small>RANK POINTS</small><strong><?php echo number_format($clan['rankPoints']); ?></strong></div><div><small>MEMBERS</small><strong><?php echo number_format($memberCount); ?></strong></div><div><small>LEADER</small><strong><?php echo htmlspecialchars($leader['pilotName'] ?? '-', ENT_QUOTES, 'UTF-8'); ?></strong></div></div>
  <div class="clan-columns"><section class="clan-panel"><span class="eyebrow">ABOUT THE CLAN</span><h2>Mission profile</h2><p><?php echo nl2br(htmlspecialchars($clan['description'], ENT_QUOTES, 'UTF-8')); ?></p></section><section class="clan-panel"><span class="eyebrow">OPERATIONS</span><h2>Command shortcuts</h2><div class="clan-actions"><a href="<?php echo DOMAIN; ?>clan/members">MEMBERS</a><a href="<?php echo DOMAIN; ?>clan/diplomacy">DIPLOMACY</a><a href="<?php echo DOMAIN; ?>clan/company">COMPANY</a></div></section></div>
</div>
