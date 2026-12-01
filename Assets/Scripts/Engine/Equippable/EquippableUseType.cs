namespace Miner.Engine.Equippable
{
  public enum EquippableUseType
  {
    NONE,

    PICKAXE_SWING
  }

  public static class EquippableUseCatalog
  {
    public static EquippableUseType GetUseType(EquippableId id)
    {
      return id switch
      {
        EquippableId.PICKAXE => EquippableUseType.PICKAXE_SWING,
        _ => EquippableUseType.NONE
      };
    }

    public static float GetUseDuration(EquippableUseType useType)
    {
      return useType switch
      {
        EquippableUseType.PICKAXE_SWING => 1f,
        _ => 0f
      };
    }

    public static float GetCooldownDuration(EquippableUseType useType)
    {
      return useType switch
      {
        EquippableUseType.PICKAXE_SWING => 0.15f,
        _ => 0f
      };
    }
  }
}
