using System;
using System.Collections.Generic;

namespace HunkLoadoutDetails
{
    // Behavioral interpretations audited against official rob-HUNK-1.5.3 DLL.
    // Numeric static fields are read from the loaded HUNK assembly, never from UI fill bars.
    internal sealed class WeaponProfile
    {
        internal string State, NotesPt, NotesEn, DamageField = "damageCoefficient", ProcField = "procCoefficient";
        internal float? FixedDamage, FixedProc, FixedDuration;
        internal int Pellets = 1;
        internal bool FixedCadence;
        internal string DamageLabelPt = "Dano por acerto", DamageLabelEn = "Damage per hit";

        internal string Render(Func<string, string, float> read, bool pt, bool notes)
        {
            float damage = FixedDamage ?? read(State, DamageField);
            float proc = FixedProc ?? read(State, ProcField);
            float duration = FixedDuration ?? read(State, "baseDuration");
            string output = Text.Line(pt ? DamageLabelPt : DamageLabelEn,
                (Pellets == 1 ? "" : Pellets + " × ") + Text.Number(damage * 100) + (pt ? "% do dano base" : "% base damage"));
            output += Text.Line("Proc coefficient", Text.Number(proc) + (pt ? " por acerto" : " per hit"));
            output += Text.Line(pt ? "Intervalo nominal do estado" : "Nominal state interval", Text.Number(duration) + (FixedCadence ? " s" : " s / AS"));
            if (duration > 0)
                output += Text.Line(pt ? "Ciclos nominais a AS=1" : "Nominal cycles at AS=1", Text.Number(1 / duration) + " / s");
            if (notes) output += (pt ? NotesPt : NotesEn) + "\n";
            return output;
        }
    }

    internal static class Profiles
    {
        private const string W = "HunkMod.SkillStates.Hunk.Weapon.";
        private const string H = "HunkMod.SkillStates.Hunk.";
        private static readonly Dictionary<string, WeaponProfile> weapons = new Dictionary<string, WeaponProfile>(StringComparer.Ordinal)
        {
            ["MUP"] = new WeaponProfile { State = W + "MUP.Shoot",
                NotesPt = "Headshot: ×1.25. Dot Sight remove falloff: ×1.5 no hitscan, ×2 no orb de Bullet Time. Gun Stock: rajada de 3; estados de 0.07/0.07/0.5 s, dano ×AS. Muzzle Brake: 600%; com Stock: 600% ×AS. High-Capacity Mag: 33 munições e recarga ×0.5. Recarga normal: 1.2 s / AS; munição reposta em 84% do estado (1.008 s / AS). Cada tiro consome 1 munição antes de modificadores.",
                NotesEn = "Headshot: ×1.25. Dot Sight removes falloff: ×1.5 hitscan, ×2 Bullet Time orb. Gun Stock: 3-round burst; 0.07/0.07/0.5 s states, damage ×AS. Muzzle Brake: 600%; with Stock: 600% ×AS. High-Capacity Mag: 33 rounds and reload ×0.5. Normal reload: 1.2 s / AS; ammo committed at 84% of state (1.008 s / AS). Each shot consumes 1 round before modifiers." },
            ["M19"] = new WeaponProfile { State = W + "M19.Shoot",
                NotesPt = "Laser integrado: sem falloff, headshot ×2. Silencer: 1800% por tiro; carregador estendido: 15 munições.",
                NotesEn = "Built-in laser: no falloff, ×2 headshots. Silencer: 1800% per shot; extended magazine: 15 rounds." },
            ["SG09"] = new WeaponProfile { State = W + "SG09.Shoot", FixedDamage = 5, FixedProc = 1, FixedDuration = 0.4f,
                NotesPt = "Headshot ×1.5; Laser Sight: ×2 e sem falloff. Muzzle Brake: 900%. Carregador estendido: 32 munições. O valor base vem de SG09.Shoot e BasePistolShot; não instancia estados de combate.",
                NotesEn = "Headshot ×1.5; Laser Sight: ×2 and no falloff. Muzzle Brake: 900%. Extended magazine: 32 rounds. Base values come from SG09.Shoot and BasePistolShot; no combat states are instantiated." },
            ["SMG"] = new WeaponProfile { State = W + "SMG.Shoot",
                NotesPt = "Moderator fixa o intervalo e faz o dano escalar com AS. Carregador estendido: 60 munições. Recarga base real nesta versão: 2.5 s / AS.",
                NotesEn = "Moderator fixes the interval and scales damage with AS. Extended magazine: 60 rounds. Actual base reload in this version: 2.5 s / AS." },
            ["AR"] = new WeaponProfile { State = W + "AssaultRifle.Shoot", NotesPt = "CQBR: valores por bala; acessórios alteram dano/comportamento.", NotesEn = "CQBR: values per bullet; attachments change damage/behavior." },
            ["BROOMHC"] = new WeaponProfile { State = W + "BroomHC.Shoot", NotesPt = "Reserva infinita; carregador de 9 ainda exige recarga. Headshot ×1.25.", NotesEn = "Infinite reserve; the 9-round magazine still requires reloading. Headshot ×1.25." },
            ["MAGNUM"] = new WeaponProfile { State = W + "Magnum.Shoot", NotesPt = "Lightning Hawk: headshot base ×1.5. Acessórios alteram dano e bônus de precisão.", NotesEn = "Lightning Hawk: base headshot ×1.5. Attachments alter damage and precision bonuses." },
            ["REVOLVER"] = new WeaponProfile { State = W + "Revolver.Shoot", NotesPt = "Quickdraw Army: headshot ×1.5. Recarga por bala; Speedloader com carregador vazio usa a duração de recarga da MUP.", NotesEn = "Quickdraw Army: headshot ×1.5. Round reload; Speedloader with an empty magazine uses MUP's reload duration." },
            ["COLT"] = new WeaponProfile { State = W + "Colt.Shoot", FixedDamage = 20, NotesPt = "Long Barrel: 4800%. Headshot ×1.5. Recarga por bala.", NotesEn = "Long Barrel: 4800%. Headshot ×1.5. Round reload." },
            ["BLUEROSE"] = new WeaponProfile { State = W + "BlueRose.Shoot", Pellets = 2, DamageLabelPt = "Dano da sequência (2 balas)", DamageLabelEn = "Sequence damage (2 bullets)", NotesPt = "Segunda bala aos 20% da duração do estado; AS e interrupções afetam a sequência. Não confundir dois acertos com proc 2.", NotesEn = "Second bullet at 20% of state duration; AS and interruptions affect the sequence. Two hits do not mean proc 2." },
            ["GOLDGUN"] = new WeaponProfile { State = W + "GoldenGun.Shoot", NotesPt = "Dano real do campo: 999 × dano base = 99900%, apesar dos 99999% do texto original.", NotesEn = "Actual field: 999 × base damage = 99900%, despite the original text saying 99999%." },
            ["SHOTGUN"] = new WeaponProfile { State = W + "Shotgun.Shoot", Pellets = 14, FixedDuration = 1.2f, NotesPt = "W-870: dano/proc por pellet; recarga por unidade, não por carregador inteiro.", NotesEn = "W-870: damage/proc per pellet; round reload, not a whole-magazine reload." },
            ["M3"] = new WeaponProfile { State = W + "M3.Shoot", Pellets = 10, FixedDuration = 0.75f, NotesPt = "Dano/proc por pellet; acessórios podem alterar a distribuição.", NotesEn = "Damage/proc per pellet; attachments can alter the pattern." },
            ["SSG"] = new WeaponProfile { State = W + "SSG.Shoot", Pellets = 16, FixedDuration = 0.9f, NotesPt = "Dano auditado: 250% por pellet (o token original ainda diz 200%). Falloff e dispersão altos.", NotesEn = "Audited damage: 250% per pellet (the original token still says 200%). High spread and falloff." },
            ["SLUGGER"] = new WeaponProfile { State = W + "Slugger.Shoot", FixedDuration = 1.2f, NotesPt = "Recarga com 3 munições restantes muda para recarga por unidade com o parâmetro da W-870.", NotesEn = "Reloading with 3 rounds remaining switches to round reload using W-870's parameter." },
            ["STREET_SWEEPER"] = new WeaponProfile { State = W + "StreetSweeper.Shoot", Pellets = 14, FixedDuration = 0.2f, NotesPt = "Proc real: 0.33 por pellet. Não somar pellets para estimar chance de proc por disparo.", NotesEn = "Actual proc: 0.33 per pellet. Do not sum pellets to estimate proc chance per shot." },
            ["FLAMETHROWER"] = new WeaponProfile { State = W + "Flamethrower.Shoot", DamageLabelPt = "Dano do tick direto", DamageLabelEn = "Direct tick damage", NotesPt = "Startup de 0.2 s / AS; depois ticks de 0.05 s / AS. Inflige queimadura; zonas no chão são ataques separados, não incluídos no dano/proc acima. Regulator dobra dano direto e intervalo entre ticks.", NotesEn = "0.2 s / AS startup; then 0.05 s / AS ticks. Ignites; ground zones are separate attacks, excluded from damage/proc above. Regulator doubles direct damage and tick interval." },
            ["MINIGUN"] = new WeaponProfile { State = W + "Minigun.Fire", DamageField = "baseDamageCoefficient", ProcField = "baseProcCoefficient", FixedDuration = 0.05f, FixedCadence = true, Pellets = 2,
                NotesPt = "2 balas e consumo de 2 munições por ciclo; intervalo fixo de 0.05 s após spin-up, limitado pelo FixedUpdate. Dano só multiplica por AS se houver SMG.moderator no inventário nesta DLL.",
                NotesEn = "2 bullets and 2 ammo consumed per cycle; fixed 0.05 s interval after spin-up, limited by FixedUpdate. This DLL multiplies damage by AS only with SMG.moderator in inventory." }
        };

        internal static bool TryGet(string id, out WeaponProfile profile) => weapons.TryGetValue(id ?? "", out profile);
        internal static IEnumerable<KeyValuePair<string, WeaponProfile>> All => weapons;
        internal static bool HasAbility(string state) => abilities.ContainsKey(state);
        internal static string Ability(string state, bool pt)
        {
            if (!abilities.TryGetValue(state, out var pair)) return "";
            return pair[pt ? 0 : 1] + "\n";
        }
        private static readonly Dictionary<string, string[]> abilities = new Dictionary<string, string[]>
        {
            [H + "SwingKnife"] = new[] {
                "Faca padrão: 200% por acerto; estado 0.95 s / AS, janela de ataque em 26.5–50% do estado; hitstop pode aumentar duração real. Bayonet: 600%; variante com bastão: 440%.\nProc coefficient: 1 por acerto.",
                "Default knife: 200% per hit; 0.95 s / AS state, attack window at 26.5–50% of state; hitstop can increase actual duration. Bayonet: 600%; bat variant: 440%.\nProc coefficient: 1 per hit." },
            [H + "SteadyAim"] = new[] { "O disparo usa a arma equipada; cooldown de mirar não é a cadência da arma. Proc depende do ataque disparado.", "Firing uses the equipped weapon; aim cooldown is not weapon fire rate. Proc depends on the fired attack." },
            [H + "Step"] = new[] { "Busca de atacante: raio base de 6 m. A esquiva e seus contra-ataques são ações distintas; não atribuir proc 1 à esquiva.", "Attacker search: base radius 6 m. Dodge and counterattacks are separate actions; do not assign proc 1 to the dodge." },
            [H + "Parry.TryParry"] = new[] { "Parry normal reabastece a utility; Perfect Parry permite contra-ataque. PerfectParry: 200% por acerto, proc 1. O reflexo específico de laser do Golem em TryParry tem explosão de 800% e proc 1.", "Normal parry replenishes utility; Perfect Parry enables a counterattack. PerfectParry: 200% per hit, proc 1. The specific Golem laser reflection in TryParry has an 800% blast with proc 1." },
            [H + "Bash"] = new[] { "Bash: 400% por alvo, raio de 5 m; estado de 1.6 s sem escala por AS. Ataque aos 12% do estado.\nProc coefficient: 1 por acerto.", "Bash: 400% per target, 5 m radius; 1.6 s state without AS scaling. Attack at 12% of state.\nProc coefficient: 1 per hit." },
            [H + "SwapWeapon"] = new[] { "Abre o menu de armas. Cooldown 0 não significa troca instantânea: o menu e o estado de troca têm seu próprio tempo.", "Opens the weapon menu. Cooldown 0 does not mean instant switching: the menu and swap state have their own timing." },
            [H + "Mayhem"] = new[] { "Ativação: explosão sem dano, raio 10 m, proc 0; concede 0.5 s de invencibilidade. A disponibilidade depende do medidor, não do cooldown 0 da SkillDef.", "Activation: zero-damage blast, 10 m radius, proc 0; grants 0.5 s invincibility. Availability depends on the gauge, not SkillDef's zero cooldown." }
        };
    }
}

