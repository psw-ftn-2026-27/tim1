using Microsoft.Extensions.DependencyInjection;

namespace Hospitality.Api;

public static class HospitalityApiExtensions
{
    public static IMvcBuilder AddHospitalityControllers(this IMvcBuilder mvc)
    {
        return mvc.AddApplicationPart(typeof(HospitalityApiExtensions).Assembly);
    }
}
