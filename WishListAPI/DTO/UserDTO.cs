namespace WishListAPI.DTO
{
    public record UserResponse(
        string Id,
        string FirstName,
        string LastName,
        string Email
    );
}
