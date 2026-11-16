using Application.UOW.SystemDefaults;

namespace Application.Factory.FactoryInterface.SystemDefaults;

public interface ISystemDefaultFactory
{
    SystemDefaultUow systemDefaultUowFactory();
}
