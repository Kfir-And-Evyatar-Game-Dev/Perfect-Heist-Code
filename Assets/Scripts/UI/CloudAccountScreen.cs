using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Login and registration screen over the menu, using the game's UI style.</summary>
public class CloudAccountScreen : MonoBehaviour
{
    // Account rules (Unity Authentication): username and password lengths.
    const int MinUsernameLength = 3, MaxUsernameLength = 20, MinPasswordLength = 8, MaxPasswordLength = 30;

    // Layout, in pixels at the 1920x1080 reference resolution, measured from the screen centre.
    const int TitleFontSize = 100, SubtitleFontSize = 40, FieldFontSize = 36, ButtonFontSize = 36, StatusFontSize = 27;
    const float TitleY = 360f, SubtitleY = 230f, UsernameY = 110f, PasswordY = 10f, StatusY = -245f;
    static readonly Vector2 TitleSize = new Vector2(1100f, 150f), SubtitleSize = new Vector2(900f, 75f);
    static readonly Vector2 FieldSize = new Vector2(800f, 80f), StatusSize = new Vector2(1000f, 150f);
    const float FieldPadX = 20f, FieldPadY = 8f;
    const float ButtonsY = -110f, ButtonOffsetX = 205f;
    static readonly Vector2 ButtonSize = new Vector2(390f, 85f);
    static readonly Vector2 Centre = UIKit.Middle;

    InputField username, password;
    Text status;
    Button login, register;
    bool busy;

    public void Build(Transform canvas)
    {
        Image shade = UIKit.NewImage("Account", canvas, UIKit.Background);
        UIKit.Stretch(shade.rectTransform);
        transform.SetParent(shade.transform, false);
        Transform panel = shade.transform;
        Text title = UIKit.NewText(panel, "PERFECT HEIST", TitleFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        Place(title.rectTransform, TitleY, TitleSize);
        Text subtitle = UIKit.NewText(panel, "Sign in to save your heist results", SubtitleFontSize, TextAnchor.MiddleCenter, Color.white);
        Place(subtitle.rectTransform, SubtitleY, SubtitleSize);
        username = Field(panel, "Username", UsernameY, false);
        password = Field(panel, "Password", PasswordY, true);
        login = UIKit.NewButton(panel, "SIGN IN", () => Submit(false), UIKit.Green, ButtonFontSize);
        UIKit.Place((RectTransform)login.transform, Centre, Centre, new Vector2(-ButtonOffsetX, ButtonsY), ButtonSize);
        register = UIKit.NewButton(panel, "CREATE ACCOUNT", () => Submit(true), UIKit.ButtonColor, ButtonFontSize);
        UIKit.Place((RectTransform)register.transform, Centre, Centre, new Vector2(ButtonOffsetX, ButtonsY), ButtonSize);
        status = UIKit.NewText(panel,
            $"New account: {MinUsernameLength}-{MaxUsernameLength} character username; password {MinPasswordLength}-{MaxPasswordLength} characters with uppercase, lowercase, number and symbol.",
            StatusFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        Place(status.rectTransform, StatusY, StatusSize);
    }

    static void Place(RectTransform rect, float y, Vector2 size) =>
        UIKit.Place(rect, Centre, Centre, new Vector2(0, y), size);

    static InputField Field(Transform parent, string hint, float y, bool secret)
    {
        Image background = UIKit.NewImage(hint, parent, UIKit.Card);
        Place(background.rectTransform, y, FieldSize);
        var field = background.gameObject.AddComponent<InputField>();
        Text value = UIKit.NewText(background.transform, "", FieldFontSize, TextAnchor.MiddleLeft, Color.white);
        UIKit.Stretch(value.rectTransform, FieldPadX, FieldPadY, FieldPadX, FieldPadY);
        Text placeholder = UIKit.NewText(background.transform, hint, FieldFontSize, TextAnchor.MiddleLeft, UIKit.Muted);
        UIKit.Stretch(placeholder.rectTransform, FieldPadX, FieldPadY, FieldPadX, FieldPadY);
        field.textComponent = value;
        field.placeholder = placeholder;
        field.targetGraphic = background;
        field.contentType = secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
        field.characterLimit = secret ? MaxPasswordLength : MaxUsernameLength;
        return field;
    }

    async void Submit(bool create)
    {
        if (busy) return;
        busy = true;
        login.interactable = register.interactable = false;
        status.text = create ? "Creating account..." : "Signing in...";
        try
        {
            await CloudProgress.Login(username.text.Trim(), password.text, create);
            password.text = "";
            if (PlayerProgress.OpeningSeen) SceneFlow.ShowMainMenu();
            else SceneFlow.ShowOpening();   // a new account sees the story once
        }
        catch (Exception ex)
        {
            if (this == null) return;
            status.text = "Account request failed. Check credentials and connection, then try again.\n" + ex.Message;
            login.interactable = register.interactable = true;
            busy = false;
        }
    }
}
