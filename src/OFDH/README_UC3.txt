OFDH - UC3 slice (author 524V0004, Team F6)

How to add it to your project (folder with OFDH.csproj, for example C:\Users\ADMIN\Downloads\OFDH_src_UC2\src\OFDH):
  1. Stop the app (Ctrl+C).
  2. Copy the files of this patch into the same folders. Four files REPLACE existing ones:
     Program.cs, Domain\Enums.cs, Views\Shared\_Layout.cshtml (the others are new).
  3. dotnet run   (a build error will be shown in the terminal: send it to me, do not edit by hand)
  4. Open http://localhost:5080/Catalogue

New files: Domain\Brand.cs, Domain\MenuItem.cs, DataAccess\BrandDA.cs, DataAccess\MenuItemDA.cs,
Controllers\CatalogueController.cs, Models\CatalogueViewModels.cs, Views\Catalogue\*.cshtml

Simplifications: admin sign-in is assumed (A-17); archived brands and items are read-only and cannot be restored (A-21);
the confirmation step is a separate page because MVC controllers do not keep state between requests.
