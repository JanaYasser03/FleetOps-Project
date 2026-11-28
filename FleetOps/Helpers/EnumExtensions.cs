using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace FleetOps.Helpers;

public static class EnumExtensions
{
    /// <summary>Returns the [Display(Name)] of an enum value, or its normal name if none is set.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }
}
