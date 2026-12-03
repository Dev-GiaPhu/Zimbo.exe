
using System;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Kiểm tra nguyên nhân World Item không tự hút.
///
/// Chỉ chạy trong Unity Editor.
/// Không thay đổi số lượng, vị trí, NetworkVariable
/// hoặc dữ liệu World Item Store.
///
/// Sử dụng các phương thức kiểm tra có sẵn của
/// ZimboWorldItem để xác định điều kiện bị thất bại.
/// </summary>
public static class ZimboWorldItemMergeDebugTools
{
    private const BindingFlags Flags =
        BindingFlags.Instance |
        BindingFlags.NonPublic |
        BindingFlags.Public;

    [MenuItem(
        "Tools/Zimbo/Inventory/Debug World Item Merge"
    )]
    private static void DebugWorldItemMerge()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning(
                "[Zimbo Merge Debug] Cần chạy Play Mode."
            );

            return;
        }

        ZimboWorldItem[] items =
            ZimboWorldItem.ActiveItems
                .Where(item =>
                    item &&
                    item.IsServer &&
                    !item.Stack.IsEmpty
                )
                .ToArray();

        if (items.Length < 2)
        {
            Debug.LogWarning(
                "[Zimbo Merge Debug] " +
                "Không có đủ hai World Item trên Server."
            );

            return;
        }

        StringBuilder report =
            new StringBuilder();

        report.AppendLine(
            "[Zimbo World Item Merge Debug]"
        );

        report.AppendLine(
            "Active Items: " + items.Length
        );

        int pairCount = 0;

        // Kiểm tra từng cặp cùng Item ID.
        // Không thực hiện gộp hoặc thay đổi vật phẩm.
        for (int i = 0; i < items.Length; i++)
        {
            for (int j = i + 1; j < items.Length; j++)
            {
                ZimboWorldItem a = items[i];
                ZimboWorldItem b = items[j];

                if (a.ItemId != b.ItemId)
                    continue;

                pairCount++;

                AppendPairReport(
                    report,
                    a,
                    b
                );
            }
        }

        report.AppendLine(
            "\nTotal Matching Pairs: " + pairCount
        );

        if (pairCount == 0)
        {
            report.AppendLine(
                "Không tìm thấy hai Item cùng ID."
            );
        }

        Debug.Log(report.ToString());
    }

    /// <summary>
    /// Kiểm tra từng điều kiện của một cặp Item.
    /// </summary>
    private static void AppendPairReport(
        StringBuilder report,
        ZimboWorldItem a,
        ZimboWorldItem b)
    {
        report.AppendLine(
            "\n=============================="
        );

        report.AppendLine(
            "Item ID: " + a.ItemId
        );

        report.AppendLine(
            "Distance XZ: " +
            Mathf.Sqrt(
                a.GetSqrDistanceXZ(
                    b.transform.position
                )
            ).ToString("F3")
        );

        report.AppendLine(
            "Same Scene: " +
            (a.gameObject.scene == b.gameObject.scene)
        );

        report.AppendLine(
            "Same Store: " +
            ReferenceEquals(
                ReadField(a, "persistenceStore"),
                ReadField(b, "persistenceStore")
            )
        );

        AppendItemReport(
            report,
            "Item A",
            a
        );

        AppendItemReport(
            report,
            "Item B",
            b
        );

        // Gọi trực tiếp điều kiện gộp hiện tại.
        // Phương thức này chỉ kiểm tra dữ liệu.
        AppendMethodResult(
            report,
            a,
            "CanMergeWith",
            new object[] { b }
        );

        // Kiểm tra cả hai đầu có nền hỗ trợ
        // và đường di chuyển không bị vật cản chặn.
        object[] pathArguments =
        {
            b,
            Vector3.zero,
            Vector3.zero
        };

        AppendMethodResult(
            report,
            a,
            "TryGetMergePath",
            pathArguments
        );

        report.AppendLine(
            "Support A: " + pathArguments[1]
        );

        report.AppendLine(
            "Support B: " + pathArguments[2]
        );
    }

    /// <summary>
    /// Ghi trạng thái riêng của từng Item.
    /// Giúp phân biệt lỗi cấu hình với lỗi vật lý
    /// và lỗi khởi tạo dữ liệu lưu trữ.
    /// </summary>
    private static void AppendItemReport(
        StringBuilder report,
        string label,
        ZimboWorldItem item)
    {
        report.AppendLine("\n" + label);

        report.AppendLine(
            "Object: " + item.name
        );

        report.AppendLine(
            "Network ID: " + item.NetworkObjectId
        );

        report.AppendLine(
            "Amount: " + item.Amount
        );

        report.AppendLine(
            "Available: " + item.IsAvailable
        );

        report.AppendLine(
            "Flying: " + item.IsFlying
        );

        report.AppendLine(
            "Position: " + item.transform.position
        );

        if (item.TryGetDefinition(
            out ZimboItemDefinition definition))
        {
            report.AppendLine(
                "Max Stack: " + definition.MaxStack
            );

            report.AppendLine(
                "Stackable: " + definition.IsStackable
            );
        }

        AppendField(
            report,
            item,
            "enableAutoMerge"
        );

        AppendField(
            report,
            item,
            "mergeRadius"
        );

        AppendField(
            report,
            item,
            "mergeDistance"
        );

        AppendField(
            report,
            item,
            "mergeReadyTime"
        );

        AppendField(
            report,
            item,
            "mergeTarget"
        );

        AppendField(
            report,
            item,
            "mergeIncoming"
        );

        AppendMethodResult(
            report,
            item,
            "HasValidMergeSettings",
            Array.Empty<object>()
        );

        AppendMethodResult(
            report,
            item,
            "CanParticipateInMerge",
            new object[] { 0 }
        );

        object[] supportArguments =
        {
            item.transform.position,
            Vector3.zero
        };

        AppendMethodResult(
            report,
            item,
            "TryGetMergeSupport",
            supportArguments
        );

        report.AppendLine(
            "Supported Position: " +
            supportArguments[1]
        );
    }

    /// <summary>
    /// Đọc trường nội bộ mà không sửa giá trị.
    /// Không yêu cầu thay đổi quyền truy cập
    /// của các trường trong World Item.
    /// </summary>
    private static object ReadField(
        ZimboWorldItem item,
        string fieldName)
    {
        FieldInfo field =
            typeof(ZimboWorldItem).GetField(
                fieldName,
                Flags
            );

        return field != null
            ? field.GetValue(item)
            : null;
    }

    private static void AppendField(
        StringBuilder report,
        ZimboWorldItem item,
        string fieldName)
    {
        FieldInfo field =
            typeof(ZimboWorldItem).GetField(
                fieldName,
                Flags
            );

        if (field == null)
        {
            report.AppendLine(
                fieldName + ": FIELD NOT FOUND"
            );

            return;
        }

        object value =
            field.GetValue(item);

        report.AppendLine(
            fieldName + ": " +
            (value != null
                ? value.ToString()
                : "NULL")
        );
    }

    /// <summary>
    /// Chỉ gọi các phương thức kiểm tra.
    /// Không gọi phương thức thay đổi gameplay.
    /// </summary>
    private static void AppendMethodResult(
        StringBuilder report,
        ZimboWorldItem item,
        string methodName,
        object[] arguments)
    {
        MethodInfo method =
            typeof(ZimboWorldItem).GetMethod(
                methodName,
                Flags
            );

        if (method == null)
        {
            report.AppendLine(
                methodName + ": METHOD NOT FOUND"
            );

            return;
        }

        try
        {
            object result =
                method.Invoke(
                    item,
                    arguments
                );

            report.AppendLine(
                methodName + ": " + result
            );
        }
        catch (Exception exception)
        {
            report.AppendLine(
                methodName + ": ERROR - " +
                exception.GetBaseException().Message
            );
        }
    }
}
