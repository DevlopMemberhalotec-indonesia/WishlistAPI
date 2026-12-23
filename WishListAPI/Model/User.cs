namespace WishListAPI.Model
{
    public record User(
        string id,
        string firstName,
        string lastName,
        string Email,
        string password,
        DateTime createAt,
        DateTime updateAt
    
        );
}
