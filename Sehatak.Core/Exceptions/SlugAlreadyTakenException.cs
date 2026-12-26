namespace Sehatak.Core.Exceptions;

public class SlugAlreadyTakenException : ConflictException
{
    public SlugAlreadyTakenException(string slug)
        : base($"The slug '{slug}' is already taken. Please choose a different one.", "AUTH.SLUG_TAKEN") { }
}
