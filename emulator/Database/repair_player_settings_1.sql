USE `server`;

-- Repairs the settings row reported by the emulator for Player 1.
-- Empty JSON objects are valid: Newtonsoft keeps the model's C# defaults
-- for fields that are not present in the object.
UPDATE `player_settings`
SET
  `audio` = '{"notSet":false,"playCombatMusic":true,"music":100,"sound":100,"voice":100}',
  `quality` = '{}',
  `classY2T` = '{}',
  `display` = '{}',
  `gameplay` = '{}',
  `window` = '{}',
  `inGameSettings` = '{}',
  `cooldowns` = '{}',
  `boundKeys` = '[]',
  `slotbarItems` = '{}',
  `premiumSlotbarItems` = '{}',
  `proActionBarItems` = '{}'
WHERE `userId` = 1;
