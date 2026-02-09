-- ============================================================
-- Hivine Betting - Букмекерская контора (Киберспорт: CS2, Dota 2)
-- База данных MySQL - схема для MySQL Workbench
-- ============================================================

-- Создание базы данных
CREATE DATABASE IF NOT EXISTS HivineBetting CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE HivineBetting;

-- ============================================================
-- Таблица ролей пользователей
-- ============================================================
CREATE TABLE IF NOT EXISTS Roles (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    Name VARCHAR(50) NOT NULL UNIQUE,
    Description VARCHAR(255)
);

INSERT INTO Roles (Name, Description) VALUES 
('User', 'Обычный пользователь'),
('Admin', 'Администратор')
ON DUPLICATE KEY UPDATE Description = VALUES(Description);

-- ============================================================
-- Таблица пользователей
-- ============================================================
CREATE TABLE IF NOT EXISTS Users (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    RoleId INT NOT NULL DEFAULT 1,
    Balance DECIMAL(18, 2) NOT NULL DEFAULT 0,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    IsActive BOOLEAN DEFAULT TRUE,
    FOREIGN KEY (RoleId) REFERENCES Roles(Id)
);

-- ============================================================
-- Таблица дисциплин (CS2, Dota 2)
-- ============================================================
CREATE TABLE IF NOT EXISTS Disciplines (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    Name VARCHAR(100) NOT NULL,
    Code VARCHAR(20) NOT NULL UNIQUE
);

INSERT INTO Disciplines (Name, Code) VALUES 
('Counter-Strike 2', 'CS2'),
('Dota 2', 'DOTA2');

-- ============================================================
-- Таблица команд
-- ============================================================
CREATE TABLE IF NOT EXISTS Teams (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    Name VARCHAR(150) NOT NULL,
    DisciplineId INT NOT NULL,
    LogoUrl VARCHAR(500),
    FOREIGN KEY (DisciplineId) REFERENCES Disciplines(Id)
);

-- ============================================================
-- Таблица турниров/лиг
-- ============================================================
CREATE TABLE IF NOT EXISTS Tournaments (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    Name VARCHAR(200) NOT NULL,
    DisciplineId INT NOT NULL,
    FOREIGN KEY (DisciplineId) REFERENCES Disciplines(Id)
);

-- Примеры команд CS2
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'NAVI', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'NAVI' AND DisciplineId = 1);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'G2 Esports', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'G2 Esports' AND DisciplineId = 1);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'Team Vitality', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'Team Vitality' AND DisciplineId = 1);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'FaZe Clan', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'FaZe Clan' AND DisciplineId = 1);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'Team Spirit', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'Team Spirit' AND DisciplineId = 1);

-- Примеры команд Dota 2
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'Team Spirit', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'Team Spirit' AND DisciplineId = 2);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'PSG.LGD', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'PSG.LGD' AND DisciplineId = 2);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'OG', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'OG' AND DisciplineId = 2);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'Tundra Esports', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'Tundra Esports' AND DisciplineId = 2);
INSERT INTO Teams (Name, DisciplineId) 
SELECT 'Gaimin Gladiators', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Teams WHERE Name = 'Gaimin Gladiators' AND DisciplineId = 2);

-- Примеры турниров
INSERT INTO Tournaments (Name, DisciplineId) 
SELECT 'BLAST Premier', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Tournaments WHERE Name = 'BLAST Premier');
INSERT INTO Tournaments (Name, DisciplineId) 
SELECT 'ESL Pro League', 1 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Tournaments WHERE Name = 'ESL Pro League');
INSERT INTO Tournaments (Name, DisciplineId) 
SELECT 'The International', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Tournaments WHERE Name = 'The International');
INSERT INTO Tournaments (Name, DisciplineId) 
SELECT 'DPC', 2 FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM Tournaments WHERE Name = 'DPC');

-- ============================================================
-- Таблица матчей (ставок)
-- ============================================================
CREATE TABLE IF NOT EXISTS Matches (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    Team1Id INT NOT NULL,
    Team2Id INT NOT NULL,
    TournamentId INT,
    DisciplineId INT NOT NULL,
    MatchDate DATETIME NOT NULL,
    BettingClosesAt DATETIME NOT NULL COMMENT 'Время окончания приёма ставок',
    SettlesAt DATETIME NOT NULL COMMENT 'Время закрытия и зачисления результатов',
    Status ENUM('Active', 'BettingClosed', 'Settled', 'Cancelled') DEFAULT 'Active',
    WinnerTeamId INT NULL COMMENT 'ID победившей команды (NULL = матч не завершён)',
    CreatedBy INT,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (Team1Id) REFERENCES Teams(Id),
    FOREIGN KEY (Team2Id) REFERENCES Teams(Id),
    FOREIGN KEY (TournamentId) REFERENCES Tournaments(Id),
    FOREIGN KEY (DisciplineId) REFERENCES Disciplines(Id),
    FOREIGN KEY (CreatedBy) REFERENCES Users(Id)
);

-- ============================================================
-- Таблица исходов ставок (П1, П2, Ничья для Dota 2)
-- ============================================================
CREATE TABLE IF NOT EXISTS BetOutcomes (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    MatchId INT NOT NULL,
    OutcomeType ENUM('Team1', 'Team2', 'Draw') NOT NULL,
    Coefficient DECIMAL(10, 2) NOT NULL DEFAULT 1.00,
    LastUpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (MatchId) REFERENCES Matches(Id) ON DELETE CASCADE,
    UNIQUE KEY unique_match_outcome (MatchId, OutcomeType)
);

-- ============================================================
-- Таблица ставок пользователей
-- ============================================================
CREATE TABLE IF NOT EXISTS UserBets (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    UserId INT NOT NULL,
    MatchId INT NOT NULL,
    BetOutcomeId INT NOT NULL,
    Amount DECIMAL(18, 2) NOT NULL,
    CoefficientAtBet DECIMAL(10, 2) NOT NULL,
    PotentialWin DECIMAL(18, 2) NOT NULL,
    Status ENUM('Pending', 'Won', 'Lost', 'Refunded') DEFAULT 'Pending',
    PlacedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    SettledAt DATETIME NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id),
    FOREIGN KEY (MatchId) REFERENCES Matches(Id),
    FOREIGN KEY (BetOutcomeId) REFERENCES BetOutcomes(Id)
);

-- ============================================================
-- Таблица истории изменения коэффициентов (для аудита)
-- ============================================================
CREATE TABLE IF NOT EXISTS CoefficientHistory (
    Id INT PRIMARY KEY AUTO_INCREMENT,
    BetOutcomeId INT NOT NULL,
    OldCoefficient DECIMAL(10, 2) NOT NULL,
    NewCoefficient DECIMAL(10, 2) NOT NULL,
    ChangedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (BetOutcomeId) REFERENCES BetOutcomes(Id)
);

-- ============================================================
-- Создание администратора по умолчанию
-- Email: admin@hivine.com, Password: Admin123!
-- ============================================================
INSERT INTO Users (Email, PasswordHash, RoleId, Balance) 
SELECT 'admin@hivine.com', SHA2('Admin123!', 256), 2, 0
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'admin@hivine.com');

-- ============================================================
-- Индексы для оптимизации
-- ============================================================
CREATE INDEX idx_users_email ON Users(Email);
CREATE INDEX idx_users_role ON Users(RoleId);
CREATE INDEX idx_matches_status ON Matches(Status);
CREATE INDEX idx_matches_discipline ON Matches(DisciplineId);
CREATE INDEX idx_matches_betting_closes ON Matches(BettingClosesAt);
CREATE INDEX idx_matches_settles ON Matches(SettlesAt);
CREATE INDEX idx_userbets_user ON UserBets(UserId);
CREATE INDEX idx_userbets_match ON UserBets(MatchId);
CREATE INDEX idx_userbets_status ON UserBets(Status);
