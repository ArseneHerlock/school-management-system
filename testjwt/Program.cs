using System;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

class Program
{
    static void Main()
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenString = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJkNzc4YjUyMS0wNTJmLTQ4NWUtOWExMC01Yzk4Yzc2Zjc5MDkiLCJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6ImQ3NzhiNTIxLTA1MmYtNDg1ZS05YTEwLTVjOThjNzZmNzkwOSIsImh0dHA6Ly9zY2hlbWFzLnhtbHNvYXAub3JnL3dzLzIwMDUvMDUvaWRlbnRpdHkvY2xhaW1zL25hbWUiOiJhZG1pbiIsImh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd3MvMjAwOC8wNi9pZGVudGl0eS9jbGFpbXMvcm9sZSI6IkFkbWluaXN0cmF0b3IiLCJleHAiOjE4MjA4MjQ1OTAsImlzcyI6IlNjaG9vbE1hbmFnZW1lbnRTeXN0ZW0uQXV0aFNlcnZpY2UiLCJhdWQiOiJTY2hvb2xNYW5hZ2VtZW50U3lzdGVtIn0.QcbXOPqea7qYUzOFr5-TRDEcQkwevb2I3EwrNDjOk1A";
        
        var jwtToken = tokenHandler.ReadJwtToken(tokenString);
        var identity = new ClaimsIdentity(jwtToken.Claims, "Bearer", ClaimsIdentity.DefaultNameClaimType, "http://schemas.microsoft.com/ws/2008/06/identity/claims/role");
        var principal = new ClaimsPrincipal(identity);
        
        Console.WriteLine("Has role Administrator: " + principal.IsInRole("Administrator"));
        foreach (var claim in jwtToken.Claims) {
            Console.WriteLine(claim.Type + " : " + claim.Value);
        }
    }
}
