public record RegisterDto(string Email, string Password, string DisplayName);
public record LoginDto(string Email, string Password);
//this is Data Transfer Object, it is used to transfer data between client and server, it is a simple object that contains only the data that we need to transfer, it is not an entity, it is not a model, it is just a simple object that we use to transfer data.
//mean in login and register we only need email, password and display name, we don't need other properties of the user, so we create these DTOs to transfer only the data that we need.
//just like filled forms in html, we only need to fill the email, password and display name, we don't need to fill other properties of the user, so we create these DTOs to transfer only the data that we need.