using Application.Core;
using Application.Factory.FactoryInterface.SystemDefaults;
using Application.UOW.SystemDefaults;

namespace Application.Factory.FactoryImplementation.SystemDefaults;

public class SystemDefaultFactory : ISystemDefaultFactory
{
    private readonly IUnitOfWork _unitOfWork;

    public SystemDefaultFactory(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public SystemDefaultUow systemDefaultUowFactory()
    {
        return new SystemDefaultUow(_unitOfWork);
    }
}
