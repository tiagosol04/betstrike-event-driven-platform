-- ============================================================
-- BETSTRIKE — BD APOSTAS
-- Script de criação de tabelas e constraints
-- ============================================================

-- Criar a base de dados (executar uma vez)
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'Apostas')
    CREATE DATABASE Apostas;
GO

USE Apostas;
GO

-- ============================================================
-- TABELA: Utilizador
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Utilizador')
CREATE TABLE Utilizador (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Nome            NVARCHAR(100)   NOT NULL,
    Email           NVARCHAR(150)   NOT NULL,
    DataRegisto     DATETIME        NOT NULL DEFAULT GETDATE(),

    CONSTRAINT UQ_Utilizador_Email UNIQUE (Email)
);
GO

-- ============================================================
-- TABELA: Jogo
-- Representa um jogo de futebol sincronizado da Plataforma de Resultados.
-- CodigoJogo: formato FUT-AAAA-JJNN (ex: FUT-2025-0103)
-- Estado: 1=Agendado, 2=EmCurso, 3=Finalizado, 4=Cancelado, 5=Adiado
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Jogo')
CREATE TABLE Jogo (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    CodigoJogo      VARCHAR(20)     NOT NULL,
    DataHora        DATETIME        NOT NULL,
    EquipaCasa      NVARCHAR(100)   NOT NULL,
    EquipaFora      NVARCHAR(100)   NOT NULL,
    Competicao      NVARCHAR(100)   NOT NULL DEFAULT 'Primeira Liga',
    Estado          INT             NOT NULL DEFAULT 1,

    CONSTRAINT UQ_Jogo_CodigoJogo UNIQUE (CodigoJogo),
    CONSTRAINT CK_Jogo_Estado CHECK (Estado BETWEEN 1 AND 5)
);
GO

-- ============================================================
-- TABELA: Resultado
-- Relação 1:1 com Jogo. DELETE CASCADE.
-- Só pode ser inserido quando o jogo está Finalizado (estado=3).
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Resultado')
CREATE TABLE Resultado (
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    JogoId              INT             NOT NULL,
    GolosCasa           INT             NOT NULL DEFAULT 0,
    GolosFora           INT             NOT NULL DEFAULT 0,
    UltimaAtualizacao   DATETIME        NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Resultado_Jogo FOREIGN KEY (JogoId) 
        REFERENCES Jogo(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_Resultado_JogoId UNIQUE (JogoId),
    CONSTRAINT CK_Resultado_GolosCasa CHECK (GolosCasa >= 0),
    CONSTRAINT CK_Resultado_GolosFora CHECK (GolosFora >= 0)
);
GO

-- ============================================================
-- TABELA: Aposta
-- EstadoAposta: 1=Pendente, 2=Ganha, 3=Perdida, 4=Anulada
-- TipoAposta: '1' (casa), 'X' (empate), '2' (fora)
-- A odd é imutável após registo (determina o prémio final).
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Aposta')
CREATE TABLE Aposta (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    JogoId          INT             NOT NULL,
    UtilizadorId    INT             NOT NULL,
    TipoAposta      CHAR(1)         NOT NULL,
    ValorApostado   DECIMAL(10,2)   NOT NULL,
    OddMomento      DECIMAL(6,2)    NOT NULL,
    EstadoAposta    INT             NOT NULL DEFAULT 1,
    DataHora        DATETIME        NOT NULL DEFAULT GETDATE(),

    CONSTRAINT FK_Aposta_Jogo FOREIGN KEY (JogoId) 
        REFERENCES Jogo(Id),
    CONSTRAINT FK_Aposta_Utilizador FOREIGN KEY (UtilizadorId) 
        REFERENCES Utilizador(Id),
    CONSTRAINT CK_Aposta_TipoAposta CHECK (TipoAposta IN ('1', 'X', '2')),
    CONSTRAINT CK_Aposta_ValorApostado CHECK (ValorApostado > 0),
    CONSTRAINT CK_Aposta_OddMomento CHECK (OddMomento > 1.0),
    CONSTRAINT CK_Aposta_EstadoAposta CHECK (EstadoAposta BETWEEN 1 AND 4)
);
GO

-- Índices para performance
CREATE INDEX IX_Aposta_JogoId ON Aposta(JogoId);
CREATE INDEX IX_Aposta_UtilizadorId ON Aposta(UtilizadorId);
CREATE INDEX IX_Aposta_EstadoAposta ON Aposta(EstadoAposta);
GO

PRINT '=== BD Apostas: Tabelas criadas com sucesso ===';
GO
