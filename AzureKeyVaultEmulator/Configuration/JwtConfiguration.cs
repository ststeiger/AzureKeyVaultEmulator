
namespace GeekTools
{


    public static class JwtConfiguration
    {
        public static string SecretKey { get; set; } = "your-super-secret-key-with-minimum-32-characters";
        public static string Issuer { get; set; } = "GeekTools";
        public static string Audience { get; set; } = "GeekTools";
        public static int ExpirationInMinutes { get; set; } = 60;

        public static string GenerateJwtToken(string username)
        {
            Microsoft.IdentityModel.Tokens.SymmetricSecurityKey securityKey = 
                new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(SecretKey));

            Microsoft.IdentityModel.Tokens.SigningCredentials credentials = 
                new Microsoft.IdentityModel.Tokens.SigningCredentials(securityKey, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

            System.Security.Claims.Claim[] claims = new[]
            {
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, username),
                new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti, System.Guid.NewGuid().ToString()),
                new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Iat, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
            };

            System.IdentityModel.Tokens.Jwt.JwtSecurityToken token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
                issuer: Issuer,
                audience: Audience,
                claims: claims,
                expires: System.DateTime.UtcNow.AddMinutes(ExpirationInMinutes),
                signingCredentials: credentials
            );

            return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
        }

        public static bool ValidateToken(string token)
        {
            System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            try
            {
                tokenHandler.ValidateToken(token, new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(SecretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ClockSkew = System.TimeSpan.Zero
                }, out Microsoft.IdentityModel.Tokens.SecurityToken validatedToken);

                return true;
            }
            catch
            {
                return false;
            }
        }
    }


} 