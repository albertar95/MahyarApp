using System;
using Mahyar.Domain.Identity;
using Mahyar.Domain.Identity.Events;
using Mahyar.Domain.SharedKernel;
using Xunit;

namespace Mahyar.Domain.Tests.Identity
{
    public class UserTests
    {
        private static User NewUser(UserId? id = null, string language = "fa") =>
            User.Register(
                id ?? UserId.New(),
                Email.Create("ali@example.com"),
                DisplayName.Create("Ali"),
                Language.Create(language),
                TimeZoneId.Create("UTC"));

        [Fact]
        public void Register_RaisesUserRegistered_AndSetsDefaultPreferencesForLanguage()
        {
            var userId = UserId.New();

            var user = NewUser(userId, "fa");

            var evt = Assert.IsType<UserRegistered>(Assert.Single(user.DomainEvents));
            Assert.Equal(userId, evt.UserId);
            Assert.Equal(Language.Create("fa"), evt.Language);
            Assert.Equal(Language.Create("fa"), user.Preferences.Language);
            Assert.Equal(Theme.System, user.Preferences.Theme);
            Assert.True(user.Preferences.NotificationsEnabled);
        }

        [Fact]
        public void UpdateProfile_RaisesUserProfileUpdated()
        {
            var user = NewUser();
            user.ClearDomainEvents();

            user.UpdateProfile(DisplayName.Create("Sara"), "A bio", null);

            Assert.IsType<UserProfileUpdated>(Assert.Single(user.DomainEvents));
            Assert.Equal("Sara", user.Profile.DisplayName.Value);
            Assert.Equal("A bio", user.Profile.Bio);
            Assert.Null(user.Profile.AvatarUrl);
        }

        [Fact]
        public void UpdatePreferences_RaisesUserPreferencesUpdated()
        {
            var user = NewUser();
            user.ClearDomainEvents();

            user.UpdatePreferences(Language.Create("en"), Theme.Dark, false);

            Assert.IsType<UserPreferencesUpdated>(Assert.Single(user.DomainEvents));
            Assert.Equal(Language.Create("en"), user.Preferences.Language);
            Assert.Equal(Theme.Dark, user.Preferences.Theme);
            Assert.False(user.Preferences.NotificationsEnabled);
        }

        [Fact]
        public void Email_Create_InvalidValue_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => Email.Create("not-an-email"));

            Assert.Equal("value", ex.ParamName);
            Assert.StartsWith("'not-an-email' is not a valid email address.", ex.Message);
        }

        [Fact]
        public void DisplayName_Create_TooShort_Throws()
        {
            var ex = Assert.Throws<ArgumentException>(() => DisplayName.Create("A"));

            Assert.Equal("value", ex.ParamName);
            Assert.StartsWith("Display name must be between 2 and 50 characters.", ex.Message);
        }
    }
}
