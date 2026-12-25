namespace WishListAPI.Model
{
    public record User(
        string Id,
        string FirstName,
        string LastName,
        string Email,
        string Password,
        DateTime CreateAt,
        DateTime UpdateAt
    );
}
