# HUNK Loadout Details — 0.1.0

Addon independente de interface para **Risk of Rain 2**, **rob-HUNK 1.5.3** e **DropPod-LookingGlass 1.16.3**. Acrescenta estatísticas auditadas às descrições das armas e habilidades do HUNK, incluindo a MUP no slot Sidearm/Misc.

**Experimental: DLL compilada e verificada estaticamente; ainda sem teste dentro do jogo.** O pacote não foi enviado ao Thunderstore. Atualizações do HUNK ou LookingGlass desativam este addon até nova auditoria.

## O que aparece

- Dano em % do dano base, proc por acerto e intervalo nominal do estado de disparo.
- Carregador e parâmetro de recarga lidos da definição de arma carregada pelo HUNK.
- Distinção entre recarga por carregador e por unidade; duração de estado não é apresentada como cadência efetiva garantida.
- Notas de acessórios e mecânicas quando auditadas, com valores base separados dos efeitos de itens/perks.
- Detalhes de faca, mira, Quickstep, Parry, Bash, Legion e ativação de Mayhem. Cooldown vem da SkillDef em tempo de execução ou do LookingGlass.
- Texto adicional em português por padrão; opção para inglês. O texto original mantém seu idioma.

### Exemplo: MUP sem modificadores

320% por bala, proc 1, carregador 16, intervalo nominal de 0.5 s dividido pela velocidade de ataque (2 ciclos/s em AS=1), recarga de 1.2 s/AS. A munição é reposta aos 84% do estado de recarga; o restante da animação ainda existe. Cancelamentos, entradas do jogador e o passo da simulação podem alterar a cadência observada.

O Gun Stock muda a lógica: rajada de três, estados de 0.07/0.07/0.5 s e dano que escala com AS. High-Capacity Mag: 33 munições, duração de recarga pela metade. Muzzle Brake: 600%. Dot Sight remove falloff; a DLL aplica headshot ×1.5 no hitscan e ×2 no orb de Bullet Time. Essas diferenças são intencionais nesta descrição, pois refletem caminhos distintos do código auditado.

## Cobertura

Perfis detalhados: **MUP, M19, SG-09 R, LE 5, CQBR, Broom HC, Lightning Hawk, Quickdraw Army, Colt Single Action Army, Blue Rose, Golden Gun, W-870, M3, SSG, Slugger, Street Sweeper, Chemical Flamethrower e Minigun**.

Inclui as nove sidearms definidas pelo HUNK (as opções disponíveis dependem da configuração e dos desbloqueios). As descrições de disparo dos 18 perfis também recebem detalhes quando usadas pelo HUD.

Uma arma selecionável encontrada sem perfil auditado recebe apenas os parâmetros de carregador/recarga e uma indicação explícita de dano/cadência/proc ainda não auditados. Scanner e Hookshot ficam com o texto original; não tratamos seus números internos como munição de armas convencionais. Passivas, perks, itens e outros personagens não recebem estatísticas inferidas. CQC, Uroboros e variações não auditadas mantêm a descrição original e o comportamento normal do LookingGlass. Não há suporte numérico universal a todo conteúdo modificado.

## Instalação

1. Instale HUNK 1.5.3, LookingGlass 1.16.3 e BepInExPack 5.4.2113 com suas dependências pelo gerenciador.
2. Importe o ZIP local do addon no gerenciador, ou copie somente `HunkLoadoutDetails.dll` para `BepInEx/plugins/HunkLoadoutDetails/` do perfil desejado.
3. Reinicie o jogo e abra a seleção do HUNK. Passe o mouse sobre MUP no loadout; verifique também a navegação por controle.
4. Confira a mensagem `Installed ... UI descriptions` no log do BepInEx. Se houver aviso de versão não suportada, mantenha as versões auditadas ou aguarde uma atualização do addon.

O arquivo `BepInEx/config/community.hunkloadoutdetails.cfg` oferece `Enabled`, `Portuguese` e `Attachment notes`. Feche e reabra o loadout após mudar configurações. Para remover o addon, exclua sua DLL e reinicie o jogo.

## Compatibilidade e implementação

O LookingGlass 1.16.3 altera `LoadoutPanelController.Row.FromSkillSlot` com IL e não acrescenta cooldown/proc às categorias `LOADOUT_SKILL_MISC` e `LOADOUT_DRONE`. Sua tabela interna de proc não contém HUNK; o fallback 1 da tabela não é evidência de proc real.

Este addon **não modifica o LookingGlass nem sua tabela interna**. Após os catálogos carregarem, associa tokens próprios apenas às `SkillDef` de apresentação selecionadas do HUNK e resolve esses tokens por um único hook em `Language.GetString(string)`. O texto original continua sendo resolvido pelo jogo em cada consulta. Assim, a frase literal da MUP pode ser complementada mesmo no slot Misc, sem outro patch no IL do loadout.

Em slots principais, quando a configuração `Ability Proc Coefficients` do LookingGlass está ligada, ele fica responsável pelo cooldown. Se ele já conhecer o proc daquela habilidade, a linha de proc do addon é omitida. Com a opção desligada, o addon exibe o cooldown base das habilidades que cobre. Sidearms não mostram o cooldown fictício 0 do slot como cadência. Blocos repetidos e valores de dano já presentes no texto original são evitados; divergências auditadas continuam visíveis.

Nenhum dano, cadência, munição, cooldown, estado de ataque, prefab de projétil ou sincronização de rede é alterado. A única escrita em campos do jogo, além da inscrição no callback de carregamento, é `SkillDef.skillDescriptionToken`. O hook é descartado e os tokens próprios são restaurados ao descarregar. Não requer alteração nos outros jogadores. Compatibilidade multiplayer, aparência, ordem de hooks e interação com mods de tradução ainda precisam de validação em jogo.

**OmniSprint não foi alterado nem incluído.**

## Fontes e verificação

Os números vêm de inspeção da DLL oficial de [rob-HUNK 1.5.3](https://thunderstore.io/c/riskofrain2/p/rob/HUNK/), pois o repositório histórico `ArcPh1r3/Hunk` retornou indisponível durante a auditoria. Para o LookingGlass foram inspecionados o [código-fonte público](https://github.com/Wet-Boys/LookingGlass/tree/b0d3ff2f7ab900907b57cf44a0d805b38247d1d2) e a DLL publicada de [DropPod-LookingGlass 1.16.3](https://thunderstore.io/c/riskofrain2/p/DropPod/LookingGlass/).

O projeto de fontes acompanha instruções de compilação, matriz de evidências e verificações reproduzíveis. Não redistribui código decompilado, DLLs, assets ou ícones dos mods originais. A licença MIT abrange apenas este addon e seu ícone original.

## English

Independent, experimental UI addon for the exact versions above. Adds audited base weapon and skill details, including the Misc sidearm slot. Set `Portuguese = false` for English additions. Compiled and statically verified; **not tested in game**. No gameplay state is patched. Unsupported HUNK/LookingGlass versions disable the addon. Some weapons/variants remain explicitly unaudited; the addon never assumes proc coefficient 1 for unknown attacks.

Credits: rob and HUNK contributors; DropPod/Wet-Boys and LookingGlass contributors; BepInEx and Risk of Rain 2 modding projects. This addon is unaffiliated with those authors, Hopoo/Gearbox or Capcom.
