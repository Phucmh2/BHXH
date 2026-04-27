using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.Services;

public class StructureValidator
{
    public List<FieldError> Validate(NormalizedTable table, List<FieldDefinition> definitions)
    {
        var errors = new List<FieldError>();
        var actualHeaders = table.Headers.Select(h => h.Trim().ToUpperInvariant()).ToHashSet();

        foreach (var def in definitions)
        {
            var fieldUpper = def.Name.ToUpperInvariant();
            if (!actualHeaders.Contains(fieldUpper))
            {
                errors.Add(new FieldError
                {
                    LoaiKiemTra   = LoaiKiemTra.CauTruc,
                    MucDo         = def.IsRequired ? MucDo.Loi : MucDo.CanhBao,
                    SoDong        = 0,
                    TenField      = def.Name,
                    GiaTriHienTai = "(thiếu cột)",
                    MoTaLoi       = $"Thiếu cột '{def.Name}'" + (def.IsRequired ? " (bắt buộc)" : " (không bắt buộc)"),
                    QuyTac        = LoaiRule.Required
                });
            }
        }

        // Không cảnh báo cột thừa — dữ liệu HIS/HCM thường có thêm cột ngoài chuẩn QĐ 4750/3176

        return errors;
    }
}
