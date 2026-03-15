#!/usr/bin/env bash
# ViaGuard AGI portunu (4573) ngrok ile dışarı açar.
# Kullanım: ./scripts/ngrok-agi.sh
# Önce ViaGuard API'yi çalıştır: cd ViaVoip.NET/src/ViaGuard.API && dotnet run

set -e
AGI_PORT="${AGI_PORT:-4574}"
echo "AGI port ${AGI_PORT} için ngrok TCP tüneli başlatılıyor..."
echo "PBX'te AGI URL: agi://<ngrok_host>:<ngrok_port>/default"
echo ""
exec ngrok tcp "$AGI_PORT"
