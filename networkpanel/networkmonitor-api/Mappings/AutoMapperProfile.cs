using networkmonitor_api.Entities;
using static networkmonitor_api.Dtos.DeviceDtos;
using static networkmonitor_api.Dtos.UserDTOs;
using static networkmonitor_api.Dtos.DeviceLogDto;
using AutoMapper;
using networkmonitor_api.Dtos;


namespace networkmonitor_api.Mappings
{
    public class AutoMapperProfile :Profile
    {
        public AutoMapperProfile()
        {
            CreateMap<Device, DeviceDtos>()
                .ForMember(dest => dest.StatusText, opt => opt.MapFrom(src => src.Status.ToString()))
                .ForMember(dest => dest.StatusColor, opt => opt.MapFrom(src => GetStatusColor(src.Status)))
                .ForMember(dest => dest.CreatedByUsername,opt => opt.MapFrom(src => src.CreatedByUser != null ? src.CreatedByUser.Username : "Test User"));
            CreateMap<CreateDeviceDto, Device>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => DeviceStatus.Unknown))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.LastSeenAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true))
                .ForMember(dest => dest.DeviceLogs, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore()); // Bu değer controller'da set edilecek

            CreateMap<UpdateDeviceDto, Device>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.IpAddress, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.LastSeenAt, opt => opt.Ignore())
                .ForMember(dest => dest.DeviceLogs, opt => opt.Ignore());

            CreateMap<User, UserDto>()
                .ForMember(dest => dest.RoleText, opt => opt.MapFrom(src => src.Role.ToString()));

            CreateMap<CreateUserDto, User>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore()) 
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.LastLoginAt, opt => opt.MapFrom(src => DateTime.UtcNow));

            CreateMap<DeviceLog, DeviceLogDto>()
                .ForMember(dest => dest.EventTypeText, opt => opt.MapFrom(src => src.EventType.ToString()))
                .ForMember(dest => dest.DeviceHostname, opt => opt.MapFrom(src => src.Device != null ? src.Device.Hostname : null))
                .ForMember(dest => dest.DeviceIpAddress, opt => opt.MapFrom(src => src.Device != null ? src.Device.IpAddress : null))
                .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.User != null ? src.User.Username : null));

            CreateMap<CreateLogDto, DeviceLog>();
        }

        private static string GetStatusColor(DeviceStatus status)
        {
            return status switch
            {
                DeviceStatus.Online => "green",
                DeviceStatus.Offline => "red",
                DeviceStatus.Unknown => "gray",
                _ => "gray"
            };
        }
    }
}
