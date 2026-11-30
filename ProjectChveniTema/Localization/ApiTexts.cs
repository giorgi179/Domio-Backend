using System.Globalization;

namespace ProjectChveniTema.Localization;

public static class ApiTexts
{
    private static readonly IReadOnlyDictionary<string, (string Ka, string En, string Ru)> Messages =
        new Dictionary<string, (string Ka, string En, string Ru)>
        {
            ["auth.invalidCredentials"] = ("ელფოსტა/ტელეფონი ან პაროლი არასწორია.", "Invalid email/phone or password.", "Неверная электронная почта/телефон или пароль."),
            ["auth.invalidPhone"] = ("ტელეფონის ნომრის ფორმატი არასწორია.", "Invalid phone number format.", "Неверный формат номера телефона."),
            ["auth.locked"] = ("ძალიან ბევრი წარუმატებელი მცდელობაა. სცადეთ მოგვიანებით.", "Too many failed attempts. Try again later.", "Слишком много неудачных попыток. Попробуйте позже."),
            ["auth.disabled"] = ("ანგარიში გამორთულია.", "Account is disabled.", "Аккаунт отключён."),
            ["auth.notVerified"] = ("ელფოსტა დადასტურებული არ არის.", "Email is not verified.", "Электронная почта не подтверждена."),
            ["auth.loginSuccess"] = ("შესვლა წარმატებულია.", "Login successful.", "Вход выполнен успешно."),
            ["auth.googleInvalid"] = ("Google-ის token არასწორია.", "Invalid Google token.", "Недействительный токен Google."),
            ["auth.googleNotVerified"] = ("Google-ის ელფოსტა დადასტურებული არ არის.", "Google email is not verified.", "Электронная почта Google не подтверждена."),
            ["auth.facebookInvalid"] = ("Facebook-ის token არასწორია.", "Invalid Facebook token.", "Недействительный токен Facebook."),
            ["auth.facebookProfile"] = ("Facebook-ის პროფილის წაკითხვა ვერ მოხერხდა.", "Could not read Facebook profile.", "Не удалось получить профиль Facebook."),
            ["auth.emailPermission"] = ("შესასვლელად ელფოსტაზე წვდომის ნებართვაა საჭირო.", "Email permission is required to sign in.", "Для входа необходимо разрешить доступ к электронной почте."),
            ["auth.refreshInvalid"] = ("განახლების token არასწორია.", "Invalid refresh token.", "Недействительный токен обновления."),
            ["auth.refreshReuse"] = ("განახლების token ხელახლა გამოიყენეს. ხელახლა შედით ანგარიშში.", "Refresh token reuse detected. Please log in again.", "Токен обновления использован повторно. Войдите в аккаунт ещё раз."),
            ["auth.refreshExpired"] = ("განახლების token-ის ვადა ამოიწურა.", "Refresh token expired.", "Срок действия токена обновления истёк."),
            ["auth.refreshed"] = ("სესია განახლდა.", "Token refreshed.", "Сессия обновлена."),
            ["auth.loggedOut"] = ("ანგარიშიდან გამოხვედით.", "Logged out.", "Вы вышли из аккаунта."),
            ["register.emailTaken"] = ("ამ ელფოსტით ანგარიში უკვე არსებობს.", "This email is already registered.", "Аккаунт с таким адресом электронной почты уже существует."),
            ["register.emailFailed"] = ("ვერიფიკაციის ელფოსტის გაგზავნა ვერ მოხერხდა. მოითხოვეთ ახალი კოდი.", "Verification email could not be sent. Please request a new code.", "Не удалось отправить письмо с кодом. Запросите новый код."),
            ["register.success"] = ("რეგისტრაცია წარმატებულია. შეამოწმეთ ელფოსტა.", "Registration successful. Check your email.", "Регистрация прошла успешно. Проверьте электронную почту."),
            ["register.userNotFound"] = ("მომხმარებელი ვერ მოიძებნა.", "User not found.", "Пользователь не найден."),
            ["register.alreadyVerified"] = ("ელფოსტა უკვე დადასტურებულია.", "Email is already verified.", "Электронная почта уже подтверждена."),
            ["register.waitSeconds"] = ("ახალი კოდის მოთხოვნამდე დაელოდეთ {0} წამს.", "Please wait {0} seconds before requesting another code.", "Перед повторным запросом кода подождите {0} сек."),
            ["register.emailFailedLater"] = ("ვერიფიკაციის ელფოსტის გაგზავნა ვერ მოხერხდა. სცადეთ მოგვიანებით.", "Verification email could not be sent. Please try again later.", "Не удалось отправить письмо с кодом. Попробуйте позже."),
            ["register.codeSent"] = ("დადასტურების კოდი გაიგზავნა.", "Verification code sent successfully.", "Код подтверждения отправлен."),
            ["register.codeNotFound"] = ("დადასტურების კოდი ვერ მოიძებნა.", "Verification code not found.", "Код подтверждения не найден."),
            ["register.codeExpired"] = ("დადასტურების კოდს ვადა გაუვიდა.", "Verification code has expired.", "Срок действия кода подтверждения истёк."),
            ["register.attemptsExceeded"] = ("დადასტურების მცდელობების რაოდენობა ამოიწურა.", "Too many verification attempts.", "Превышено количество попыток подтверждения."),
            ["register.codeInvalid"] = ("დადასტურების კოდი არასწორია.", "Invalid verification code.", "Неверный код подтверждения."),
            ["register.verified"] = ("ელფოსტა დადასტურდა.", "Email verified successfully.", "Электронная почта подтверждена."),
            ["email.subject"] = ("ელფოსტის დადასტურება", "Email verification", "Подтверждение электронной почты"),
            ["email.body"] = ("თქვენი დადასტურების კოდია: {0}. კოდის ვადა 5 წუთია.", "Your verification code is: {0}. It expires in 5 minutes.", "Ваш код подтверждения: {0}. Срок действия кода — 5 минут."),
            ["request.invalid"] = ("მოთხოვნის მონაცემები არასწორია. შეამოწმეთ ველები.", "The request is invalid. Check the submitted fields.", "Некорректный запрос. Проверьте заполненные поля.")
        };

    public static string Get(string key, params object?[] arguments)
    {
        if (!Messages.TryGetValue(key, out var message))
            throw new KeyNotFoundException($"No localized API message is registered for '{key}'.");

        var template = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "en" => message.En,
            "ru" => message.Ru,
            _ => message.Ka
        };

        return arguments.Length == 0
            ? template
            : string.Format(CultureInfo.CurrentCulture, template, arguments);
    }
}
