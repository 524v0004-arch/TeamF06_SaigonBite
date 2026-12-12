OFDH - UC1 to UC4 in one project (author 524V0004, Team F6)

Run (Windows, SQL Server LocalDB):
  1. In SSMS run, from the repository root: 01_create_database_and_tables.sql, then 02_seed_data.sql.
  2. Open Command Prompt in this folder (the one with OFDH.csproj).
  3. dotnet run
  4. Open http://localhost:5080  (starts at UC1)

Reset the demo data between tests: run 01 and 02 again.
Test switches in appsettings.json: "Gateway": { "RefundFails": true } (UC2 RefundPending), { "ChargeFails": true } (UC1 declined payment). Restart after changing.
Role links in the header only simulate sign-in (A-17); Reports (UC4) open for the Manager role only (FR20).
