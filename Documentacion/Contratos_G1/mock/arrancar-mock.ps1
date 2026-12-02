# Arranca el mock de identidad G1 en https://localhost:7180 (requiere el runtime de ASP.NET Core 10).
# La primera vez: dotnet dev-certs https --trust
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'https://localhost:7180;http://localhost:5180'
dotnet "$PSScriptRoot/G1.Identity.Mock.dll"
