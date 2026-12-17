using Microsoft.AspNetCore.Components.Authorization;

namespace SuggestionAppUI.Helpers;

public static class AuthenticationStateProviderHelpers
{
   public static async Task<UserModel?> GetUserFromObjectIdAsync(
      this AuthenticationStateProvider provider,
      IUserData userData)
   {
      var authState = await provider.GetAuthenticationStateAsync();
      var objectId = authState.User.Claims.FirstOrDefault(c => c.Type == "oid")?.Value;
      return await userData.GetUserByObjectId(objectId ?? "");
   }
}
