using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.Interfaces;

public interface IValidationRuleProvider
{
    string BangCode { get; }
    List<FieldDefinition> GetFieldDefinitions();
}
