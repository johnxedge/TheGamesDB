# TheGamesDB Metadata (plugin para Playnite)

## Compilar
1. Instala Visual Studio (desarrollo de escritorio .NET) o el .NET SDK.
2. `dotnet build -c Release` (o abre el .csproj en Visual Studio).
3. Si cambia tu versión de Playnite, ajusta la versión de `PlayniteSDK` en el .csproj.

## Probar
Copia el contenido de `bin/Release/net462/` (dll + extension.yaml) a
`%AppData%\Playnite\Extensions\TgdbMetadata\` y reinicia Playnite.

## Empaquetar
`Toolbox.exe pack "bin\Release\net462" "salida"` genera el .pext.

## Usar
Ajustes del plugin -> pega tu API key -> "Probar clave". Luego usa
"Descargar metadatos" y elige TheGamesDB.

## Antes de publicar
- Cambia `Author` en extension.yaml.
- Edita `installer.yaml` con tu URL pública real.
- Opcional: añade icon.png y la línea `Icon: icon.png` en extension.yaml.
