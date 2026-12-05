# Compilar e empacotar

Requisitos: .NET SDK 8, PowerShell 7 para os scripts, acesso às três fontes NuGet declaradas em `NuGet.Config`. Não precisa ter o jogo, SDK Unity, HUNK ou LookingGlass instalados para compilar. As referências vêm de pacotes públicos; o projeto não inclui DLLs proprietárias.

Na pasta raiz do projeto:

```powershell
dotnet restore src/HunkLoadoutDetails.csproj --locked-mode
dotnet build src/HunkLoadoutDetails.csproj -c Release --no-restore
pwsh -NoProfile -File ./Build.ps1
```

DLL: `src/bin/Release/netstandard2.1/HunkLoadoutDetails.dll`.
Pacote validado localmente: `dist/HunkLoadoutDetails-0.1.0.zip`.
O arquivo `src/packages.lock.json` fixa dependências transitivas. Não coloque as DLLs de referência do diretório de compilação no ZIP. O script seleciona apenas a DLL do addon.

## Repetir a auditoria estática

Obtenha os pacotes oficiais abaixo e extraia-os em uma pasta de trabalho separada:

- [rob-HUNK-1.5.3](https://thunderstore.io/package/download/rob/HUNK/1.5.3/): `HunkMod.dll` na raiz.
- [DropPod-LookingGlass-1.16.3](https://thunderstore.io/package/download/DropPod/LookingGlass/1.16.3/): `plugins/LookingGlass/LookingGlass.dll`.

Depois execute (ajustando os caminhos):

```powershell
pwsh -NoProfile -File ./Verify.ps1 -HunkDll C:/work/HUNK/HunkMod.dll -LookingGlassDll C:/work/LookingGlass/plugins/LookingGlass/LookingGlass.dll
```

O verificador checa os hashes oficiais, compila o addon e os testes e usa Mono.Cecil para inspecionar as DLLs sem carregar HUNK, LookingGlass ou Unity. Valida os campos e baselines dos 18 perfis, pellets, metadados BepInEx, esquema da tabela de proc, exclusão Misc, escrita limitada a metadados de descrição/callback de carga e composição de texto. Isso não equivale a executar o plugin no jogo.

Para reproduzir a leitura humana da DLL:

```powershell
dotnet tool install ilspycmd --tool-path ./work/tools --version 9.1.0.7988
./work/tools/ilspycmd -t HunkMod.Modules.Weapons.MUP C:/work/HUNK/HunkMod.dll
./work/tools/ilspycmd -t HunkMod.SkillStates.Hunk.Weapon.MUP.Shoot C:/work/HUNK/HunkMod.dll
```

## Ícone e publicação

O ícone original `icon.png` mede 256×256. Seu desenho pode ser reproduzido no Windows com `tools/New-Icon.ps1`; não é necessário para compilar. Não depende de imagens do HUNK ou de terceiros.

O ZIP tem `README.md`, `manifest.json`, `icon.png`, `CHANGELOG.md` e `LICENSE` na raiz; a DLL fica em `plugins/HunkLoadoutDetails/`. O manifest usa nomes de pacotes Thunderstore, distintos dos GUIDs BepInEx. Dependências transitivas de HUNK e LookingGlass são resolvidas pelo gerenciador; não são embutidas.

O campo `website_url` está vazio porque ainda não existe repositório público deste addon. Ele é válido assim; preencha com seu repositório quando o publicar. O namespace/team do Thunderstore é escolhido na conta de upload, não deve ser inventado no manifest. Revise se o nome do pacote está disponível. Validação local da estrutura não confirma aceitação pelo servidor Thunderstore.

Antes de recomendar a versão ao público, execute os testes manuais de `VALIDATION.md`. Atualizar uma dependência requer auditar novamente comportamento e campos, ajustar a guarda de versões e refazer a matriz de evidências; não basta subir o número do manifest.
