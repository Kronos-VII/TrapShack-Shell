
namespace TrapShack.Shell.Core.Configuration
{
    public interface IPortable
    {
        void EnablePortableMode();
        void DisablePortableMode();
        void MoveUserDataFolder(string fromLocation, string toLocation);
        void VerifyUserDataAfterMove(string fromLocation, string toLocation);
        bool CanUpdatePortability();
    }
}