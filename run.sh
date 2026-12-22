#!/bin/sh
# Запуск игры на Linux (требуется установленный .NET SDK: https://dot.net)
cd "$(dirname "$0")"
exec dotnet run
