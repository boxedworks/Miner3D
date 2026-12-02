namespace Miner.Engine.Item
{
  public enum ItemUseType
  {
    NONE,

    PICKAXE_SWING
  }

  public static class ItemUseCatalog
  {
    public static ItemUseType GetUseType(ItemId id)
    {
      return id switch
      {
        ItemId.PICKAXE => ItemUseType.PICKAXE_SWING,
        _ => ItemUseType.NONE
      };
    }

    public static float GetUseDuration(ItemUseType useType)
    {
      return useType switch
      {
        ItemUseType.PICKAXE_SWING => 1f,
        _ => 0f
      };
    }

    public static float GetCooldownDuration(ItemUseType useType)
    {
      return useType switch
      {
        ItemUseType.PICKAXE_SWING => 0.15f,
        _ => 0f
      };
    }
  }
}
