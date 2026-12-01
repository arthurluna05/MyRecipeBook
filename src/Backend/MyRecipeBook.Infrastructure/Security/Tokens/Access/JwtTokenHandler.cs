using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MyRecipeBook.Domain.Entities;
using MyRecipeBook.Domain.Security.Tokens;
using System.Security;
using System.Security.Claims;
using System.Text;

namespace MyRecipeBook.Infrastructure.Security.Tokens.Access;

internal sealed class JwtTokenHandler : IAccessTokenGenerator // Classe que vai ser responsável pela implementação do JWT, sealed para nenhuma outra classe fazer herança
{
    private readonly uint _expirationTimeMinutes; // quantidade em minutos da validade do token
    private readonly string _signingKey; // chave de assinatura de token

    public JwtTokenHandler(uint expirationTimeMinutes, string signingKey)
    {
        _expirationTimeMinutes = expirationTimeMinutes;
        _signingKey = signingKey;
    }

    public string Generate(User user)
    {

        var claims = new List<Claim> //definindo Claims
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString())
        };

        var tokenDescriptor = new SecurityTokenDescriptor // fazendo a descrição do Token
        {
            Expires = DateTime.UtcNow.AddMinutes(_expirationTimeMinutes), // estabelecendo quando token vai ser expirado, recebe a propriedade _expirationTimeMinutes  
            SigningCredentials = new SigningCredentials(Credentials(), SecurityAlgorithms.HmacSha256),// definindo chave de assinatura e algoritmo
            Subject = new ClaimsIdentity(claims) // definindo payload
        };

        var handler = new JsonWebTokenHandler(); // chamando  funcao para indicar que é um token

        return handler.CreateToken(tokenDescriptor); //criando token
    }

    private SymmetricSecurityKey Credentials() // Funcao para retornar a Key necessaria 
    {
       var keyBytes = Encoding.UTF8.GetBytes(_signingKey); // transformando a string em Bytes

        return new SymmetricSecurityKey(keyBytes);
    }
}
