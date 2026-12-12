CREATE TABLE IF NOT EXISTS `server_admins` (
  `userId` bigint(20) NOT NULL,
  `role` varchar(32) NOT NULL DEFAULT 'admin',
  `createdAt` timestamp NOT NULL DEFAULT current_timestamp(),
  PRIMARY KEY (`userId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `server_announcements` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `title` varchar(120) NOT NULL,
  `body` text NOT NULL,
  `level` enum('info','success','warning','danger') NOT NULL DEFAULT 'info',
  `active` tinyint(1) NOT NULL DEFAULT 1,
  `createdBy` bigint(20) NOT NULL DEFAULT 0,
  `createdAt` timestamp NOT NULL DEFAULT current_timestamp(),
  PRIMARY KEY (`id`), KEY `active_created` (`active`,`createdAt`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `server_ship_shop` (
  `shipID` int(11) NOT NULL,
  `price` bigint(20) NOT NULL DEFAULT 0,
  `priceType` enum('uridium','credits') NOT NULL DEFAULT 'uridium',
  `active` tinyint(1) NOT NULL DEFAULT 1,
  `featured` tinyint(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`shipID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Kendi hesap ID'n ile yetkilendir:
-- INSERT INTO server_admins (userId, role) VALUES (1, 'owner');
