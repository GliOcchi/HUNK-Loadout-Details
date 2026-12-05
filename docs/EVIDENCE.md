# Auditoria de fontes e números

Data: 2026-10-27. Não houve execução de Risk of Rain 2.

## Artefatos examinados

| Componente | Identidade conferida | Origem e impressão digital |
|---|---|---|
| HUNK | `rob-HUNK-1.5.3`; BepInEx `com.rob.Hunk`, versão `1.5.3` | [Download oficial](https://thunderstore.io/package/download/rob/HUNK/1.5.3/); `HunkMod.dll` SHA-256 `09BB1932D6BFD0BAF2D57094DE485D2D1C63C8536D2E8E9F971A8FB120FBE8EA` |
| LookingGlass | `DropPod-LookingGlass-1.16.3`; BepInEx `droppod.lookingglass`, versão `1.16.3` | [Download oficial](https://thunderstore.io/package/download/DropPod/LookingGlass/1.16.3/); DLL SHA-256 `C6E03938F5F5C76E05326477DA5413D77794CF12597F8DF8901F7580108DEB7A` |
| LookingGlass fonte | commit `b0d3ff2f7ab900907b57cf44a0d805b38247d1d2` | [Repositório fixado](https://github.com/Wet-Boys/LookingGlass/tree/b0d3ff2f7ab900907b57cf44a0d805b38247d1d2) |

O endereço histórico [ArcPh1r3/Hunk](https://github.com/ArcPh1r3/Hunk) retornou indisponível (`Repository not found`). Isso não demonstra que nenhum outro repositório exista. A evidência usada para HUNK é a DLL do pacote oficial, lida com ILSpyCmd **9.1.0.7988**, não uma versão antiga presumida como atual. O código decompilado e assets do HUNK ficaram fora dos entregáveis.

## LookingGlass: caminho dos tooltips

[ItemStats.cs](https://github.com/Wet-Boys/LookingGlass/blob/b0d3ff2f7ab900907b57cf44a0d805b38247d1d2/LookingGlass/ItemStats/ItemStats.cs), método `AddProcCDToLoadoutPanel`:

1. Instala um `ILHook` em `RoR2.UI.LoadoutPanelController.Row.FromSkillSlot`.
2. Substitui a leitura de `SkillDef.skillDescriptionToken` por um delegado que recebe `SkillDef` e categoria. O patch depende de um campo e do local IL 2.
3. Exclui `LOADOUT_SKILL_MISC` e `LOADOUT_DRONE`.
4. Com `Ability Proc Coefficients` ligado, resolve a descrição original e acrescenta `baseRechargeInterval`. Acrescenta proc somente se o token estiver registrado, excluindo valor -1, e texto extra se disponível.
5. No HUD, `SkillIcon_SkillInfoCDProc` também parte de `Language.GetString(skillDescriptionToken)` e acrescenta cooldown/proc.

[ProcCoefficientData.cs](https://github.com/Wet-Boys/LookingGlass/blob/b0d3ff2f7ab900907b57cf44a0d805b38247d1d2/LookingGlass/ItemStats/ProcCoefficientData.cs): classe interna, dicionários estáticos públicos `skills` e `skillsAdditional`. Não há entradas `ROB_HUNK_` na versão publicada examinada. `GetProcCoefficient` retorna 1 se desconhecido, mas os chamadores usam `hasProcCoefficient`; esse fallback não foi usado para inventar proc do HUNK.

Modificar só a tabela de proc não resolveria o slot Misc nem forneceria dano/munição/recarga. Repetir outro patch no IL da mesma função aumentaria a dependência da ordem dos mods e dos locais IL. A solução adotada não toca nesses hooks: modifica somente tokens de descrição de SkillDefs específicas e resolve seus textos no método público `Language.GetString(string)`.

## HUNK: dados auditados

Namespace base dos estados de arma: `HunkMod.SkillStates.Hunk.Weapon.`. Salvo indicação, a classe é `<nome>.Shoot`. Os valores abaixo são baselines da DLL, sem crítico, falloff, itens, perks ou acessórios. Não são medições de cadência no jogo.

| Perfil / classe | Coeficiente de dano | Proc por acerto | Intervalo do estado em AS=1 | Multiplicidade |
|---|---:|---:|---:|---:|
| MUP | 3.2 | 1 | 0.5 s | 1 |
| M19 | 5 | 1 | 0.6 s | 1 |
| SG09 / BasePistolShot | 5 | 1 | 0.4 s | 1 |
| SMG | 1.1 | 1 | 0.12 s | 1 |
| AR / AssaultRifle | 3.85 | 1 | 0.2 s | 1 |
| BroomHC | 1.8 | 1 | 0.5 s | 1 |
| Magnum | 15 | 1 | 1 s | 1 |
| Revolver | 12 | 1 | 0.15 s | 1 |
| Colt | 20 (getter sem Long Barrel) | 1 | 1 s | 1 |
| BlueRose | 38 | 1 | 0.8 s | até 2 balas sequenciais |
| GoldenGun | 999 | 5 | 0.8 s | 1 |
| Shotgun | 1.5 | 1 | 1.2 s | 14 pellets |
| M3 | 1.3 | 1 | 0.75 s | 10 pellets |
| SSG | 2.5 | 1 | 0.9 s | 16 pellets |
| Slugger | 30 | 1 | 1.2 s | 1 |
| StreetSweeper | 0.24 | 0.33 | 0.2 s | 14 pellets |
| Flamethrower | 1.75 no tick direto | 1 no tick direto | 0.05 s após startup | 1 |
| Minigun.Fire | 2.5 | 1 | 0.05 s fixos após spin-up | 2 balas / ciclo |

Coeficiente ×100 produz a porcentagem. Os campos estáticos são lidos da DLL carregada a cada renderização. `SG09` usa getters virtuais e `Colt.damageCoefficient` depende de acessórios: seus baselines foram auditados e declarados explicitamente, sem instanciar estados que exigem um corpo no jogo. Intervalos em campos de instância e quantidade de pellets também são baselines auditados. Minigun usa `baseDamageCoefficient`, `baseProcCoefficient` e `OnFireAuthority`/`FixedUpdate`.

`GetMinimumInterruptPriority`, disponibilidade de stock, teclas, ramo de mira, pausas de impacto e FixedUpdate podem antecipar ou atrasar a repetição. Por isso o addon chama `1/baseDuration` de **ciclos nominais**, não de disparos efetivos medidos. MUP permite interrupção aos 75% da duração do estado; seu estado base de 0.5 s não estabelece sozinho um limite de 2 tiros/s.

### MUP e descrições literais

A inicialização de `HunkMod.Modules.Survivors.Hunk` cria uma SkillDef de sidearm cujo `skillNameToken` é `ROB_HUNK_WEAPON_MUP_NAME`, mas a descrição é uma frase literal de economia de munição. A descrição de tiro, `ROB_HUNK_BODY_SHOOT_MUP_DESCRIPTION`, pertence a outra SkillDef. Resolver apenas o segundo token não corrigiria a seleção da sidearm.

- `HunkMod.Modules.Weapons.MUP`: `magSize=16`, `reloadDuration=1.2`, `magPickupMultiplier=2`, `startingMags=1`. O multiplicador de pickup não é mostrado como uma quantidade fixa de balas.
- `MUP.Shoot.OnEnter`: duração `baseDuration/attackSpeedStat`; com Gun Stock, usa duração fixa e o contador `mupQueuedShots` (0.07 s para os tiros enfileirados, 0.5 s na recuperação).
- `MUP.Shoot.Fire`: dano `3.2*damageStat`; Stock multiplica por attackSpeedStat. Muzzle Brake troca coeficiente para 6, também escalado com AS se Stock estiver presente. Proc do BulletAttack vem do campo estático; o orb de Bullet Time usa 1.
- Callback de headshot hitscan: ×1.25 sem Dot Sight, ×1.5 com Dot Sight. No caminho do orb: ×1.25 ou ×2. Dot Sight remove falloff no hitscan.
- `HunkMod.Modules.Components.HunkController.getMagSize`: Extended Mag da MUP muda para 33; Purity e outros modificadores são aplicados depois.
- `Reload.OnEnter`: divide a recarga da arma por AS; Extended Mag da MUP multiplica por 0.5. Siege Ready multiplica por 0.25. `Reload.FixedUpdate` chama `FinishReload` em 0.84 da duração e sai normalmente em 1.0.
- `HunkController.ConsumeAmmo` recebe uma unidade por chamada do tiro da MUP; modificadores globais podem mudar o consumo efetivo.

### Outras divergências relevantes

- SSG: token antigo diz 16×200%; campo executado diz 16×250%.
- Golden Gun: token diz 99999%; coeficiente executado é 999, logo 99900%.
- LE 5: parâmetro de recarga da definição atual é 2.5 s, independentemente de changelogs antigos mencionarem 2.2 s.
- Minigun: nesta DLL o multiplicador de AS no dano fica condicionado à posse de `SMG.moderator`; não é tratado como universal.
- `PerfectParry.OnEnter`: coeficiente de ataque melee 2, herdando proc 1. O reflexo específico do laser de Golem em `Parry.TryParry.SearchAttacker` tem explosão de coeficiente 8 e proc 1. O addon não repete o 800% histórico como se todos os caminhos de parry fossem iguais.
- Regulator da Flamethrower dobra dano direto **e intervalo de tick**; zonas de chão são ataques separados, excluídos do resumo do tick.

### Habilidades

- `SwingKnife.OnEnter`: coeficiente 2, baseDuration 0.95, attackStartTime 0.265, attackEndTime 0.5; Bayonet 6 e bastão 4.4. `BaseMeleeAttack` fornece proc 1 e divide duração por AS. Não usamos 0.8 s de changelog antigo.
- `Step`: checkRadius 6. Não atribuímos proc de ataque à esquiva.
- `Bash`: dano 4, proc 1, radius 5, duração 1.6 fixa, ataque em 0.12 da duração.
- `Mayhem.OnEnter`: BlastAttack de dano 0, proc 0, radius 10; HiddenInvincibility 0.5 s. O medidor governa a disponibilidade; cooldown 0 não significa uso livre.
- `SteadyAim`: usa a arma equipada. Seu cooldown de SkillDef não é fire rate.
- `SwapWeapon`: menu e estado de troca têm duração própria; não os confundimos com cooldown de SkillDef.

## Limites da evidência

A análise verifica constantes, campos, caminhos de chamada e composição de texto. Não mede desempenho, cadência observada, altura dos tooltips, controle, multiplayer ou convivência com patches de terceiros. Mods que alteram semântica, constantes não estáticas ou SkillDefs depois do carregamento podem exigir suporte específico. A guarda de versão não compara hash em tempo de execução; os hashes servem à reprodução da auditoria.

