-- Test ship using the existing client asset:
-- spacemap/graphics/ships/ship_goliath_design_sovereign.swf
-- resources.xml id: ship_goliath_design_sovereign

INSERT INTO server_ships
(
  shipID, baseShipId, lootID, name, health, shield, speed,
  lasers, generators, cargo, aggressive, damage, respawnable, reward
)
VALUES
(
  900, 10, 'ship_goliath_design_sovereign', 'Test Sovereign',
  256000, 0, 300, 15, 15, 0, 0, 0, 0,
  '{"Experience":51200,"Honor":512,"Credits":0,"Uridium":512}'
)
ON DUPLICATE KEY UPDATE
  baseShipId = VALUES(baseShipId), lootID = VALUES(lootID),
  name = VALUES(name), health = VALUES(health), shield = VALUES(shield),
  speed = VALUES(speed), lasers = VALUES(lasers), generators = VALUES(generators),
  cargo = VALUES(cargo), aggressive = VALUES(aggressive), damage = VALUES(damage),
  respawnable = VALUES(respawnable), reward = VALUES(reward);

-- After choosing the test account, grant ownership once:
-- UPDATE player_equipment
-- SET items = JSON_SET(items, '$.ships',
--   JSON_ARRAY_APPEND(COALESCE(JSON_EXTRACT(items, '$.ships'), JSON_ARRAY()), '$', 900))
-- WHERE userId = 123;
