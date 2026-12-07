using UnityEngine;

/// <summary>
/// Điểm Loot gắn trên bề mặt đồ vật trong Chunk prefab:
/// mặt bàn, mặt thùng, kệ...
///
/// Đặt Transform này đúng trên bề mặt (gốc của World Item sẽ
/// nằm tại đây). Khi Chunk được tải lần đầu trong một World,
/// Server tung xác suất và bảng Loot một lần duy nhất:
/// - có Loot: sinh World Item đứng yên tại điểm này,
///   Player nhặt trực tiếp như vật phẩm thường;
/// - không có Loot: điểm vẫn được đánh dấu đã xử lý.
///
/// Kết quả được lưu theo World nên không sinh lại khi Chunk
/// unload/reload hay tải lại World. Không sinh Loot ngẫu nhiên
/// trên mặt đất trống: chỉ đối tượng có Component này mới là
/// nguồn Loot bề mặt.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboLootSurfacePoint : ZimboLootSourceBase
{
    [Header("1. Loot trên bề mặt")]

    [Tooltip(
        "Bảng Loot cho điểm này.\n" +
        "Thường dùng bảng có Min/Max Rolls = 1 để mỗi bề mặt " +
        "chỉ có một vật phẩm.\n" +
        "Để trống: điểm không bao giờ sinh vật phẩm."
    )]
    [SerializeField]
    private ZimboLootTable lootTable;

    [Tooltip(
        "Tỉ lệ phần trăm điểm này có Loot khi Chunk được tải " +
        "lần đầu trong World.\n" +
        "0: không bao giờ. 100: luôn có (trừ khi bảng Loot rỗng " +
        "theo Empty Chance của bảng).\n" +
        "Chỉ tung một lần cho mỗi World."
    )]
    [Range(0f, 100f)]
    [SerializeField]
    private float spawnChance = 50f;

    [Tooltip(
        "Khoảng cách giữa các Stack khi bảng Loot cho ra nhiều " +
        "Stack, đơn vị mét Unity.\n" +
        "Stack đầu tiên nằm đúng tại điểm, các Stack sau xếp " +
        "vòng quanh. Đặt nhỏ để vật phẩm không rơi khỏi mặt bàn."
    )]
    [Min(0f)]
    [SerializeField]
    private float stackSpacing = 0.2f;

    public ZimboLootTable LootTable => lootTable;

    public float SpawnChance => spawnChance;

    public float StackSpacing => stackSpacing;

    protected override void OnStateApplied(
        ZimboLootSourceState state)
    {
        // Điểm bề mặt không có hình ảnh riêng.
        // Vật phẩm sinh ra là World Item độc lập.
    }

    private void OnValidate()
    {
        spawnChance = Mathf.Clamp(spawnChance, 0f, 100f);
        stackSpacing = Mathf.Max(0f, stackSpacing);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.9f);
        Gizmos.DrawWireCube(
            transform.position + Vector3.up * 0.05f,
            new Vector3(0.25f, 0.1f, 0.25f)
        );
    }
}
