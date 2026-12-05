using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using MonoMod.RuntimeDetour;
using RoR2;
using RoR2.Skills;

namespace HunkLoadoutDetails
{
    [BepInPlugin(Guid, "HUNK Loadout Details", "0.1.0")]
    [BepInDependency(HunkGuid)]
    [BepInDependency(GlassGuid)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "community.hunkloadoutdetails";
        internal const string HunkGuid = "com.rob.Hunk";
        internal const string GlassGuid = "droppod.lookingglass";
        private readonly Dictionary<string, Description> descriptions = new Dictionary<string, Description>();
        private readonly List<Tuple<SkillDef, string, string>> replacements = new List<Tuple<SkillDef, string, string>>();
        private Hook languageHook;
        private ConfigEntry<bool> enabledText, portuguese, attachments;
        private bool reportedFailure;
        private Assembly hunkAssembly;

        private void Awake()
        {
            enabledText = Config.Bind("Display", "Enabled", true, "Show additional descriptions. Reopen loadout after changes.");
            portuguese = Config.Bind("Display", "Portuguese", true, "Portuguese details; false uses English. Original text keeps its language.");
            attachments = Config.Bind("Display", "Attachment notes", true, "Show audited attachment mechanics where available.");
            RoR2Application.onLoad += Install;
        }

        private void Install()
        {
            // Exact version gate: semantic interpretation of fields must be audited again after updates.
            if (Chainloader.PluginInfos[HunkGuid].Metadata.Version != new Version(1, 5, 3) ||
                Chainloader.PluginInfos[GlassGuid].Metadata.Version != new Version(1, 16, 3))
            {
                Logger.LogWarning("Unsupported HUNK/LookingGlass version. Descriptions disabled; supported: 1.5.3 / 1.16.3.");
                return;
            }
            try
            {
                hunkAssembly = Chainloader.PluginInfos[HunkGuid].Instance.GetType().Assembly;
                var catalog = hunkAssembly.GetType("HunkMod.HunkWeaponCatalog", true);
                var weapons = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (object weapon in (IEnumerable)catalog.GetField("weaponDefs").GetValue(null))
                {
                    string name = Read<string>(weapon, "nameToken");
                    // Clones share tokens. The first entry is the base definition, not a mutated clone.
                    if (!weapons.ContainsKey(name)) weapons.Add(name, weapon);
                }
                var body = BodyCatalog.FindBodyPrefab("RobHunkBody");
                if (!body) throw new InvalidOperationException("RobHunkBody not found.");
                var locator = body.GetComponent<SkillLocator>();
                foreach (var slot in body.GetComponents<GenericSkill>())
                {
                    if (!slot.skillFamily || slot.hideInCharacterSelect) continue;
                    bool standard = slot == locator.primary || slot == locator.secondary || slot == locator.utility || slot == locator.special;
                    foreach (var variant in slot.skillFamily.variants)
                    {
                        var skill = variant.skillDef;
                        if (!skill) continue;
                        weapons.TryGetValue(skill.skillNameToken ?? "", out var weapon);
                        Add(skill, weapon, standard);
                    }
                }
                // Also enrich weapon firing descriptions used by the HUD. No item tokens are changed.
                foreach (var weapon in weapons.Values)
                {
                    string name = Read<string>(weapon, "nameToken");
                    if (!Profiles.TryGet(WeaponId(name), out _)) continue;
                    Add(Read<SkillDef>(weapon, "primarySkillDef"), weapon, true);
                }
                languageHook = new Hook(typeof(Language).GetMethod(nameof(Language.GetString), new[] { typeof(string) }),
                    typeof(Plugin).GetMethod(nameof(GetString), BindingFlags.NonPublic | BindingFlags.Instance), this);
                Logger.LogInfo($"Installed {descriptions.Count} UI descriptions. No gameplay states patched.");
            }
            catch (Exception ex)
            {
                Restore();
                Logger.LogError("Description installation failed; original descriptions restored. " + ex);
            }
        }

        private void Add(SkillDef skill, object weapon, bool standard)
        {
            if (!skill || replacements.Exists(x => x.Item1 == skill)) return;
            string state = skill.activationState.stateType?.FullName ?? "";
            string weaponId = weapon == null ? null : WeaponId(Read<string>(weapon, "nameToken"));
            if (weaponId == "SCANNER" || weaponId == "GRAPPLEGUN") return;
            // Do not label unrelated passives/tools with artificial cooldowns or proc values.
            if (weapon == null && !Profiles.HasAbility(state)) return;
            string original = skill.skillDescriptionToken;
            if (string.IsNullOrEmpty(original)) return;
            string key = "HLD_DESCRIPTION_" + descriptions.Count;
            descriptions.Add(key, new Description(original, skill, weapon, weaponId, state, standard));
            replacements.Add(Tuple.Create(skill, original, key));
            // Presentation metadata only. Never write damage, stock, cooldown, activation state, or weapon fields.
            skill.skillDescriptionToken = key;
        }

        private string GetString(Func<string, string> orig, string token)
        {
            if (token == null || !descriptions.TryGetValue(token, out var desc)) return orig(token);
            string original = orig(desc.Original);
            if (!enabledText.Value) return original;
            try
            {
                string details = desc.Weapon == null
                    ? Profiles.Ability(desc.State, portuguese.Value)
                    : WeaponDetails(desc);
                bool glass = GlassShowsStats();
                if (desc.Weapon == null && (!desc.Standard || !glass))
                    details += Text.Line(portuguese.Value ? "Cooldown base" : "Base cooldown", Text.Number(desc.Skill.baseRechargeInterval) + " s");
                // LookingGlass uses a closed, internal proc table. Read it only; never assume its fallback 1 is real.
                if (desc.Standard && glass && GlassHasProc(desc.Skill.skillNameToken))
                    details = Text.RemoveProcLine(details);
                return Text.Append(original, details, portuguese.Value);
            }
            catch (Exception ex)
            {
                if (!reportedFailure) { reportedFailure = true; Logger.LogWarning("Could not render details; using original text. " + ex); }
                return original;
            }
        }

        private string WeaponDetails(Description desc)
        {
            bool pt = portuguese.Value;
            object w = desc.Weapon;
            string details = "";
            if (Profiles.TryGet(desc.WeaponId, out var profile))
                details = profile.Render((type, field) => StaticFloat(type, field), pt, attachments.Value);
            else
                details = pt ? "Dano, cadência e proc: ainda não auditados para esta arma.\n" : "Damage, cadence and proc: not yet audited for this weapon.\n";
            int mag = Read<int>(w, "magSize");
            bool infinite = Read<bool>(w, "isInfinite");
            bool rounds = Read<bool>(w, "roundReload");
            details += Text.Line(pt ? "Carregador base" : "Base magazine", mag.ToString());
            if (infinite) details += (pt ? "Reserva infinita; a arma ainda pode exigir recarga.\n" : "Infinite reserve; the weapon may still require reloading.\n");
            float reload = Read<float>(w, "reloadDuration");
            details += Text.Line(rounds ? (pt ? "Início da recarga por unidade" : "Per-round reload startup") : (pt ? "Parâmetro base de recarga" : "Base reload parameter"), Text.Number(reload) + " s / AS");
            if (rounds) details += pt ? "Recarga por unidade: o valor acima não é o tempo para encher o carregador.\n" : "Round reload: the value above is not the time to fill the magazine.\n";
            details += pt ? "AS = multiplicador de velocidade de ataque. Valores base, sem itens, perks ou acessórios; duração do estado não é garantia de cadência efetiva.\n" : "AS = attack-speed multiplier. Base values before items, perks or attachments; state duration does not guarantee effective fire rate.\n";
            return details;
        }

        private float StaticFloat(string type, string field)
        {
            var info = hunkAssembly.GetType(type, true).GetField(field, BindingFlags.Public | BindingFlags.Static);
            if (info == null || info.FieldType != typeof(float)) throw new MissingFieldException(type, field);
            float value = (float)info.GetValue(null);
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0) throw new InvalidOperationException("Invalid stat: " + field);
            return value;
        }

        private static T Read<T>(object obj, string field) => (T)obj.GetType().GetField(field).GetValue(obj);
        private static string WeaponId(string token) => token.StartsWith("ROB_HUNK_WEAPON_", StringComparison.Ordinal) && token.EndsWith("_NAME", StringComparison.Ordinal)
            ? token.Substring(16, token.Length - 21) : "";
        private static bool GlassShowsStats()
        {
            var cfg = Chainloader.PluginInfos[GlassGuid].Instance.Config;
            return cfg.TryGetEntry<bool>(new ConfigDefinition("Misc", "Ability Proc Coefficients"), out var entry) && entry.Value;
        }
        private static bool GlassHasProc(string name)
        {
            var type = Chainloader.PluginInfos[GlassGuid].Instance.GetType().Assembly.GetType("LookingGlass.ItemStatsNameSpace.ProcCoefficientData");
            var field = type?.GetField("skills", BindingFlags.Public | BindingFlags.Static);
            var dict = field?.GetValue(null) as IDictionary;
            return name != null && dict != null && dict.Contains(name) && Convert.ToSingle(dict[name]) != -1;
        }
        private void Restore()
        {
            foreach (var item in replacements)
                if (item.Item1 && item.Item1.skillDescriptionToken == item.Item3) item.Item1.skillDescriptionToken = item.Item2;
            replacements.Clear();
            languageHook?.Dispose();
            languageHook = null;
            descriptions.Clear();
        }
        private void OnDestroy() { RoR2Application.onLoad -= Install; Restore(); }

        private sealed class Description
        {
            public readonly string Original, WeaponId, State;
            public readonly SkillDef Skill;
            public readonly object Weapon;
            public readonly bool Standard;
            public Description(string original, SkillDef skill, object weapon, string id, string state, bool standard)
            { Original = original; Skill = skill; Weapon = weapon; WeaponId = id; State = state; Standard = standard; }
        }
    }
}
