# Estado de validação

## Realizado

- Conferência das versões atuais nas páginas e pacotes oficiais em 2026-10-27.
- Inspeção do fonte LookingGlass no commit registrado e do esquema da DLL publicada.
- Leitura da DLL oficial HUNK 1.5.3; auditoria dos valores, caminhos de ataque, recarga e descrições literais.
- Compilação real da DLL netstandard2.1 com .NET SDK 8.0.427 e referências BepInEx/Unity/RoR2. Nenhum stub usado.
- Verificador estático: **266 asserções aprovadas**, incluindo 18 perfis, esquema publicado e composição de texto.
- Compilação do addon e do verificador: zero avisos e zero erros nas execuções finais registradas.
- Ícone original 256×256 renderizado e inspecionado visualmente.

Durante uma restauração sem rede, a consulta de vulnerabilidades NuGet emitiu NU1900. A restauração foi repetida com rede e os builds finais passaram sem avisos. Não foi tratado como confirmação de segurança do mod.

## Não realizado

Não se iniciou Risk of Rain 2, não se carregou a DLL pelo BepInEx, não se confirmou a renderização real de nenhum tooltip e não se testou multiplayer. O pacote não foi publicado nem enviado a um validador remoto. A guarda de versões e a verificação estática reduzem erros previsíveis, mas não confirmam a ordem de execução dos hooks ou o layout no cliente.

## Roteiro manual pendente

1. Criar um perfil de teste separado com HUNK 1.5.3, LookingGlass 1.16.3, BepInExPack 5.4.2113 e dependências transitivas. Manter o perfil estável e OmniSprint intactos.
2. Importar o ZIP local. Conferir carregamento sem exceções e mensagem `Installed ... UI descriptions`.
3. Abrir HUNK → Sidearm → MUP. Confirmar frase original, bloco único, 320%, proc 1, 16 munições e recarga base 1.2 s/AS. Não deve aparecer cooldown 0 do slot como fire rate.
4. Testar as nove sidearms disponíveis, incluindo opções bloqueadas, e reabrir o menu várias vezes. Não deve haver acúmulo de texto. Conferir resoluções de tela, escalas de UI e navegação por controle; notas longas podem exigir ajuste de tamanho.
5. Testar slots principais com `Ability Proc Coefficients` ligado/desligado no LookingGlass. Cooldown deve aparecer uma única vez. Confirmar dados de faca, mira, esquiva, parry, bash, Legion e Mayhem quando disponíveis.
6. Entrar numa partida. Verificar descrições do HUD/scoreboard após trocar de arma, aplicar acessórios e mudar idioma. Os números apresentados são baselines; notas distinguem as variações.
7. Conferir MUP sem/com Stock, Dot Sight, Extended Mag e Muzzle Brake. Observar consumo/recarga/ataques antes e depois de remover o addon; suas mecânicas devem permanecer iguais.
8. Desligar `Enabled`, reabrir o menu e conferir texto original. Reiniciar sem o addon; não devem restar tokens `HLD_DESCRIPTION_`.
9. Testar uma versão diferente de HUNK ou LookingGlass em perfil separado: esperar aviso e nenhum token substituído.
10. Testar multiplayer com o addon só no cliente, depois com host e cliente. Conferir que não haja exigência de rede, erros de catálogo ou mudança de dano.
11. Se houver pacote de tradução, ScrollableLobbyUI ou outro mod de tooltips, repetir seleção, HUD e troca de idioma. Registrar conflitos antes de ampliar suporte.

Os itens desta lista são critérios de aceitação pendentes, não alegações de teste concluído.
