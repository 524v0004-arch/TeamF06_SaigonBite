OFDH - UC2 thin slice (author 524V0004, Team F6)

Run:
  1. SQL Server LocalDB database SaigonBiteOFDH must exist (run Database/01 and 02 in SSMS).
  2. Open Command Prompt in this folder (the one with OFDH.csproj).
  3. dotnet run
  4. Open http://localhost:5080

Reset the demo data between tests: run 01_create_database_and_tables.sql and 02_seed_data.sql again.
Test the RefundPending path: set "RefundFails": true in appsettings.json and restart.
