using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Offline patcher for The Forest Windows x64. Gestionar.ps1 verifies the input
// and output hashes before installing. The game needs no extra runtime DLL.
internal static class JCMIC
{
    const string Inventory = "TheForest.Items.Inventory.";
    const string Storage = "TheForest.Items.Core.ItemStorage/InventoryItemX";
    const string Helper = "LocalMods.JCMICLimits";
    static readonly int[] Stacks = {
        29, 31, 41, 43, 49, 53, 54, 56, 57, 67, 68, 71, 82, 89, 92, 94, 97, 98,
        99, 100, 109, 112, 113, 114, 115, 116, 126, 129, 131, 132, 137,
        144, 175, 178, 204, 206, 211, 212, 213, 262, 275, 276, 277, 278,
        292, 293, 301, 307
    };

    static void Check(bool valid, string issue)
    {
        if (!valid) throw new InvalidDataException(issue);
    }

    static MethodDefinition Expand(ModuleDefinition module, int factor)
    {
        var type = new TypeDefinition("LocalMods", "JCMICLimits",
            TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit,
            module.TypeSystem.Object);
        module.Types.Add(type);
        var expand = new MethodDefinition("Expanded",
            MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig,
            module.TypeSystem.Int32);
        type.Methods.Add(expand);
        expand.Parameters.Add(new ParameterDefinition("limit", ParameterAttributes.None, module.TypeSystem.Int32));
        expand.Parameters.Add(new ParameterDefinition("id", ParameterAttributes.None, module.TypeSystem.Int32));
        var il = expand.Body.GetILProcessor();
        var unchanged = il.Create(OpCodes.Ldarg_0);
        var scale = il.Create(OpCodes.Ldarg_0);
        // Only normal, bounded stacks. Keep sentinel values and prevent overflow.
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldc_I4_2);
        il.Emit(OpCodes.Blt, unchanged);
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldc_I4, Int32.MaxValue / factor);
        il.Emit(OpCodes.Bgt, unchanged);
        // Constant-time lookup with no allocations or initialization in the game.
        var targets = Enumerable.Repeat(unchanged, Stacks.Max() + 1).ToArray();
        foreach (int id in Stacks) targets[id] = scale;
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Switch, targets);
        il.Append(unchanged);
        il.Emit(OpCodes.Ret);
        il.Append(scale);
        il.Emit(OpCodes.Ldc_I4, factor);
        il.Emit(OpCodes.Mul);
        il.Emit(OpCodes.Ret);
        return expand;
    }

    public static void Patch(ModuleDefinition module, int factor)
    {
        Check(module.GetType(Helper) == null, "JCMIC is already present.");
        var item = module.GetType(Inventory + "InventoryItem");
        var storage = module.GetType(Storage);
        var player = module.GetType(Inventory + "PlayerInventory");
        var getter = item.Methods.Single(m => m.Name == "get_MaxAmount");
        var lookup = player.Methods.Single(m => m.Name == "GetMaxAmountOf");
        var getEnd = getter.Body.Instructions.Last();
        var lookupEnd = lookup.Body.Instructions.Last();
        Check(storage.BaseType.FullName == item.FullName && storage.IsNestedPublic,
            "Unsupported container type.");
        Check(getEnd.Offset == 13 && getEnd.OpCode == OpCodes.Ret && getEnd.Previous.OpCode == OpCodes.Add,
            "Unexpected inventory capacity calculation.");
        Check(lookupEnd.Offset == 66 && lookupEnd.OpCode == OpCodes.Ret &&
            lookupEnd.Previous.OpCode == OpCodes.Ldloc_0 &&
            lookup.Body.Instructions.Any(i => i.Offset == 29 && i.Operand == getter &&
                i.Next.OpCode == OpCodes.Ret), "Unexpected inventory lookup.");
        JC.Edit(getter); JC.Edit(lookup); var expand = Expand(module, factor);

        // The original sum includes bag upgrades. Leave raw and serialized fields intact.
        var il = getter.Body.GetILProcessor();
        il.InsertBefore(getEnd, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(getEnd, il.Create(OpCodes.Isinst, storage));
        il.InsertBefore(getEnd, il.Create(OpCodes.Brtrue, getEnd));
        il.InsertBefore(getEnd, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(getEnd, il.Create(OpCodes.Ldfld, item.Fields.Single(f => f.Name == "_itemId")));
        il.InsertBefore(getEnd, il.Create(OpCodes.Call, expand));

        // Only the database fallback needs scaling. The cached path calls the getter.
        il = lookup.Body.GetILProcessor();
        il.InsertBefore(lookupEnd, il.Create(OpCodes.Ldarg_1));
        il.InsertBefore(lookupEnd, il.Create(OpCodes.Call, expand));
    }

}