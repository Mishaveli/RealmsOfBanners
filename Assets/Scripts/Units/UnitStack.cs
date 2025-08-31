using System;

[Serializable]
public class UnitStack
{
    public UnitDef def;
    public int count;

    public int PowerAttack => (def ? def.attack : 0) * count;
    public int PowerDefense => (def ? def.defense : 0) * count;
}
