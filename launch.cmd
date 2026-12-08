@echo off
setlocal

pushd "%~dp0"
dotnet run --project "Grades.Client\Grades.Client.csproj" --launch-profile http
set "exitCode=%ERRORLEVEL%"
popd

exit /b %exitCode%
