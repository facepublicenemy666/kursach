# Курсовая: ИС рекламного агентства (вариант 13)

Папки:
  AdAgency/        — программа (консольное приложение, .NET 8)
  AdAgency.Tests/  — автотесты (40 проверок, без внешних пакетов)

Графическая версия (Windows Forms, нужны Windows и .NET 8): откройте AdAgency.sln в Visual Studio 2022,
выберите запускаемым проект AdAgency.Gui и нажмите F5.
Консольная версия:  dotnet run --project AdAgency
Запуск тестов:      dotnet run --project AdAgency.Tests -c Release

Данные хранятся в agency.json рядом с программой (фото — в папке photos).
Другую папку для данных можно передать первым аргументом: dotnet run --project AdAgency -- <папка>
