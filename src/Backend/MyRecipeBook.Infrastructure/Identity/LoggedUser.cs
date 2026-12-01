using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using MyRecipeBook.Domain.Entities;
using MyRecipeBook.Domain.Identity;
using MyRecipeBook.Domain.Security.Tokens;
using MyRecipeBook.Infrastructure.DataAccess;
using System;
using System.Collections.Generic;
using System.Text;

namespace MyRecipeBook.Infrastructure.Identity;

internal class LoggedUser : ILoggedUser // classe que implementa a interface ILoggedUser, que é usada para pegar o usuario logado
{
    private readonly IAccessTokenProvider _accessTokenProvider;
    private readonly MyRecipeBookDbContext _dbContext;

    public LoggedUser(IAccessTokenProvider accessTokenProvider, MyRecipeBookDbContext dbContext) // construtor que recebe o IAccessTokenProvider e o MyRecipeBookDbContext
    {
        _accessTokenProvider = accessTokenProvider;
        _dbContext = dbContext;
    }

    public async Task<User> Get()
    {
        var userId = GetUserId();

        return await _dbContext.Users.AsNoTracking().FirstAsync(user => user.Active && user.Id == userId);
    }

    public Guid GetUserId() // funcao para pegar o id do usuario logado
    {
        var accessToken = _accessTokenProvider.GetToken(); // pega o token de acesso do usuario logado

        var handler = new JsonWebTokenHandler(); // cria um handler para ler o token

        var jsonWebToken= handler.ReadJsonWebToken(accessToken); // pega o token de acesso do usuario logado e transforma em um objeto JsonWebToken

        var subject = jsonWebToken.Subject; // pega o subject do token de acesso do usuario logado, que é o id do usuario logado

        return Guid.Parse(subject);// transforma o subject em um Guid e retorna
    }
}