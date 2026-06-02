#!/bin/bash
set -e

/opt/mssql/bin/sqlservr &

echo "A aguardar que o SQL Server arranque..."

until /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SA_PASSWORD" -C -Q "SET NOCOUNT ON; SELECT 1" > /dev/null 2>&1
do
  sleep 2
done

echo "SQL Server aceitou ligaÃ§Ã£o. A aguardar estabilizaÃ§Ã£o completa..."
sleep 15

echo "A executar scripts da base de dados..."

/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/01_Apostas_Tabelas.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/02_Pagamentos_Tabelas.sql

echo "A aguardar que as bases Apostas e Pagamentos fiquem ONLINE..."

until /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SA_PASSWORD" -C -Q "SET NOCOUNT ON; IF DB_ID('Apostas') IS NOT NULL AND DATABASEPROPERTYEX('Apostas','Status') = 'ONLINE' SELECT 1 ELSE RAISERROR('Apostas ainda nÃ£o estÃ¡ ONLINE',16,1)" > /dev/null 2>&1
do
  sleep 2
done

until /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SA_PASSWORD" -C -Q "SET NOCOUNT ON; IF DB_ID('Pagamentos') IS NOT NULL AND DATABASEPROPERTYEX('Pagamentos','Status') = 'ONLINE' SELECT 1 ELSE RAISERROR('Pagamentos ainda nÃ£o estÃ¡ ONLINE',16,1)" > /dev/null 2>&1
do
  sleep 2
done

echo "Bases online. A executar procedures, trigger e seed..."

/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/03_Apostas_StoredProcedures.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/04_Trigger_Apostas_Pagamentos.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/05_DadosTeste.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/08_Multiplas.sql

echo "InicializaÃ§Ã£o da base de dados concluÃ­da."

wait