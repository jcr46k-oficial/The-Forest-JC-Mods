using System.Linq;
using Mono.Cecil.Cil;

// The original tooltip, amount label and pickup messages are left intact.
// Only shorten the wait before opening a tooltip.
internal static class JCQOL {
    public static void Patch(){
        var m=JC.Edit(JC.Find("HudGui","ShowItemInfoViewDelayed"));
        var delay=JC.At(m,338);
        JC.Require(delay.OpCode==OpCodes.Ldc_R4 && (float)delay.Operand==0.2f,"Espera inesperada");
        delay.Operand=0.08f;
    }
}
