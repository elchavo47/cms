-- Prevent valid emulator setting JSON from being truncated at 512 characters.
ALTER TABLE player_settings
  MODIFY audio TEXT NOT NULL,
  MODIFY quality TEXT NOT NULL,
  MODIFY classY2T TEXT NOT NULL,
  MODIFY display TEXT NOT NULL,
  MODIFY gameplay TEXT NOT NULL,
  MODIFY window TEXT NOT NULL,
  MODIFY boundKeys TEXT NOT NULL,
  MODIFY inGameSettings TEXT NOT NULL,
  MODIFY cooldowns TEXT NOT NULL,
  MODIFY slotbarItems TEXT NOT NULL,
  MODIFY premiumSlotbarItems TEXT NOT NULL,
  MODIFY proActionBarItems TEXT NOT NULL;
