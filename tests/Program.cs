using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HunkLoadoutDetails;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class Program
{
    static int checks;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL: " + name); checks++; }
    static TypeDefinition Type(ModuleDefinition module, string name) => module.Types.Single(t => t.FullName == name);
    static IEnumerable<Instruction> Code(TypeDefinition t) => t.Methods.Where(m => m.HasBody).SelectMany(m => m.Body.Instructions);
    static float InitialFloat(TypeDefinition t, string field, bool isStatic = true)
    {
        var definition = t.Fields.Single(f => f.Name == field);
        Check(definition.IsStatic == isStatic && definition.FieldType.FullName == "System.Single", t.Name + "." + field + " schema");
        var ctor = t.Methods.Single(m => m.Name == (isStatic ? ".cctor" : ".ctor"));
        var ins = ctor.Body.Instructions;
        for (int i = 1; i < ins.Count; i++)
            if (ins[i].Operand is FieldReference f && f.Name == field && ins[i - 1].OpCode == OpCodes.Ldc_R4) return (float)ins[i - 1].Operand;
        throw new Exception("No direct initializer: " + t.FullName + "." + field);
    }
    static bool HasFloat(TypeDefinition t, float value) => Code(t).Any(i => i.OpCode == OpCodes.Ldc_R4 && Math.Abs((float)i.Operand - value) < 0.0001f);
    static void PluginVersion(ModuleDefinition module, string guid, string version)
    {
        var attr = module.Types.SelectMany(t => t.CustomAttributes).Single(a => a.AttributeType.Name == "BepInPlugin");
        Check((string)attr.ConstructorArguments[0].Value == guid && (string)attr.ConstructorArguments[2].Value == version, "Published plugin metadata " + guid);
    }
    static int Main(string[] args)
    {
        if (args.Length != 3) { Console.Error.WriteLine("Usage: Verification HunkMod.dll LookingGlass.dll HunkLoadoutDetails.dll"); return 2; }
        using var hunk = ModuleDefinition.ReadModule(args[0]);
        using var glass = ModuleDefinition.ReadModule(args[1]);
        using var addon = ModuleDefinition.ReadModule(args[2]);
        PluginVersion(hunk, "com.rob.Hunk", "1.5.3");
        PluginVersion(glass, "droppod.lookingglass", "1.16.3");
        PluginVersion(addon, "community.hunkloadoutdetails", "0.1.0");
        string[] weaponFields = { "nameToken", "primarySkillDef", "magSize", "isInfinite", "roundReload", "reloadDuration" };
        foreach (string field in weaponFields) Check(Type(hunk, "HunkWeaponDef").Fields.Any(f => f.Name == field && f.IsPublic), "Weapon field " + field);
        Check(Type(hunk, "HunkMod.HunkWeaponCatalog").Fields.Any(f => f.Name == "weaponDefs" && f.IsPublic && f.IsStatic), "Weapon catalog schema");
        var expected = new Dictionary<string, float[]> {
            ["MUP"] = new[] {3.2f,1f,0.5f}, ["M19"] = new[] {5f,1f,0.6f}, ["SG09"] = new[] {5f,1f,0.4f},
            ["SMG"] = new[] {1.1f,1f,0.12f}, ["AR"] = new[] {3.85f,1f,0.2f}, ["BROOMHC"] = new[] {1.8f,1f,0.5f},
            ["MAGNUM"] = new[] {15f,1f,1f}, ["REVOLVER"] = new[] {12f,1f,0.15f}, ["COLT"] = new[] {20f,1f,1f},
            ["BLUEROSE"] = new[] {38f,1f,0.8f}, ["GOLDGUN"] = new[] {999f,5f,0.8f}, ["SHOTGUN"] = new[] {1.5f,1f,1.2f},
            ["M3"] = new[] {1.3f,1f,0.75f}, ["SSG"] = new[] {2.5f,1f,0.9f}, ["SLUGGER"] = new[] {30f,1f,1.2f},
            ["STREET_SWEEPER"] = new[] {0.24f,0.33f,0.2f}, ["FLAMETHROWER"] = new[] {1.75f,1f,0.05f}, ["MINIGUN"] = new[] {2.5f,1f,0.05f}
        };
        foreach (var pair in Profiles.All)
        {
            var p = pair.Value;
            var t = Type(hunk, p.State);
            float d = p.FixedDamage ?? InitialFloat(t, p.DamageField);
            float proc = p.FixedProc ?? InitialFloat(t, p.ProcField);
            float interval = p.FixedDuration ?? InitialFloat(t, "baseDuration");
            Check(Math.Abs(d - expected[pair.Key][0]) < 0.0001f, pair.Key + " damage");
            Check(Math.Abs(proc - expected[pair.Key][1]) < 0.0001f, pair.Key + " proc");
            Check(Math.Abs(interval - expected[pair.Key][2]) < 0.0001f, pair.Key + " interval");
            if (p.FixedDuration.HasValue && pair.Key != "SG09" && pair.Key != "MINIGUN")
                Check(InitialFloat(t, "baseDuration", false) == p.FixedDuration, pair.Key + " instance initializer");
            if (pair.Key == "SG09")
            {
                Check(HasFloat(t, 5) && HasFloat(t, 9) && HasFloat(t, 0.4f), "SG09 getters");
                Check(HasFloat(Type(hunk, "HunkMod.SkillStates.Hunk.Weapon.Base.BasePistolShot"), 1), "SG09 inherited proc");
            }
            if (pair.Key == "COLT") Check(HasFloat(t, 20) && HasFloat(t, 48), "Colt getter");
            if (pair.Key == "MINIGUN") Check(HasFloat(t, 0.05f), "Minigun fixed interval");
            if (t.Fields.Any(f => f.Name == "bulletCount" && f.IsStatic))
            {
                var ins = t.Methods.Single(m => m.Name == ".cctor").Body.Instructions;
                var store = ins.Single(i => i.Operand is FieldReference f && f.Name == "bulletCount" && i.OpCode == OpCodes.Stsfld);
                Check(store.Previous.OpCode == OpCodes.Ldc_I4_S && Convert.ToInt32(store.Previous.Operand) == p.Pellets, pair.Key + " pellets");
            }
            foreach (bool pt in new[] {false, true})
            {
                string rendered = p.Render((state, field) => InitialFloat(Type(hunk, state), field), pt, true);
                Check(!rendered.Contains("NaN") && rendered.Contains("Proc coefficient:"), pair.Key + " rendering");
            }
        }
        var mup = Type(hunk, "HunkMod.SkillStates.Hunk.Weapon.MUP.Shoot");
        foreach (float f in new[] {0.07f,6f,1.25f,1.5f,2f}) Check(HasFloat(mup,f), "MUP mechanic constant " + f);
        Check(HasFloat(Type(hunk,"HunkMod.SkillStates.Hunk.Reload"),0.84f), "Reload ammo commit fraction");
        var lg = Type(glass, "LookingGlass.ItemStatsNameSpace.ItemStats");
        var loadout = lg.Methods.Single(m => m.Name == "AddProcCDToLoadoutPanel");
        Check(loadout.HasBody && Code(lg).Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "Ability Proc Coefficients"), "LookingGlass feature/config schema");
        // Compiler emits the category branch inside a nested closure.
        var allTypes = glass.Types.SelectMany(Flatten).ToArray();
        Check(allTypes.SelectMany(Code).Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "LOADOUT_SKILL_MISC"), "Published Misc exclusion");
        var procType = Type(glass,"LookingGlass.ItemStatsNameSpace.ProcCoefficientData");
        Check(procType.Fields.Any(f => f.Name == "skills" && f.IsPublic && f.IsStatic), "LookingGlass proc dictionary schema");
        Check(!Code(procType).Any(i => i.OpCode == OpCodes.Ldstr && ((string)i.Operand).StartsWith("ROB_HUNK_")), "No existing HUNK proc registrations");
        var externalStores = addon.Types.SelectMany(Flatten).SelectMany(Code).Where(i => i.OpCode == OpCodes.Stfld || i.OpCode == OpCodes.Stsfld)
            .Select(i => (FieldReference)i.Operand).Where(f => f.DeclaringType.Scope.Name != addon.Name).ToArray();
        Check(externalStores.Any(f => f.Name == "skillDescriptionToken") && externalStores.All(f =>
            (f.DeclaringType.FullName == "RoR2.Skills.SkillDef" && f.Name == "skillDescriptionToken") ||
            (f.DeclaringType.FullName == "RoR2.RoR2Application" && f.Name == "onLoad")), "External writes limited to description metadata and load callback subscription");
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
        Check(Text.Number(0.12f) == "0.12", "Locale-independent decimals");
        string a = Text.Append("Flavor", "Proc coefficient: 1\n", true);
        Check(Text.Append(a,"anything",true) == a, "Idempotent rendering");
        Check(Text.RemoveProcLine("Damage: 320%\nProc coefficient: 1\nCooldown: 0") == "Damage: 320%\nCooldown: 0", "Remove only proc line");
        Check(!Text.Append("Shoot for <style=cIsDamage>320% damage</style>.", "Dano: 320% do dano base\nProc coefficient: 1", true).Contains("Dano:"), "Identical damage omitted");
        Check(Text.Append("16x200% damage", "Dano: 16 × 250%\nProc coefficient: 1", true).Contains("250%"), "Corrected damage retained");
        Console.WriteLine($"PASS: {checks} assertions; 18 weapon profiles, published assembly schemas, UI metadata writes and load callback verified. No game executed.");
        return 0;
    }
    static IEnumerable<TypeDefinition> Flatten(TypeDefinition t) { yield return t; foreach (var n in t.NestedTypes.SelectMany(Flatten)) yield return n; }
}
