#!/bin/bash
set -e

/opt/mssql/bin/sqlservr &

echo "A aguardar que o SQL Server arranque..."

until /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$SA_PASSWORD" -C -Q "SELECT 1" > /dev/null 2>&1
do
  sleep 2
done

echo "SQL Server pronto. A executar scripts..."

/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/01_Apostas_Tabelas.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/02_Pagamentos_Tabelas.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/03_Apostas_StoredProcedures.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/04_Trigger_Apostas_Pagamentos.sql
/opt/mssql-tools18/bin/sqlcmd -b -S localhost -U sa -P "$SA_PASSWORD" -C -i /usr/config/Scripts/05_DadosTeste.sql

echo "Inicialização da base de dados concluída."

wait