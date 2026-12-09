namespace MeetingRoomBooking.Core.Ports;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
