using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Login and registration screen over the menu, using the game's UI style.</summary>
public class CloudAccountScreen : MonoBehaviour
{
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
        Text title = UIKit.NewText(panel, "PERFECT HEIST", 100, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        Place(title.rectTransform, 360, 1100, 150);
        Text subtitle = UIKit.NewText(panel, "Sign in to save your heist results", 40, TextAnchor.MiddleCenter, Color.white);
        Place(subtitle.rectTransform, 230, 900, 75);
        username = Field(panel, "Username", 110, false);
        password = Field(panel, "Password", 10, true);
        login = UIKit.NewButton(panel, "SIGN IN", () => Submit(false), UIKit.Green, 36);
        UIKit.Place((RectTransform)login.transform, Vector2.one * .5f, Vector2.one * .5f,
            new Vector2(-205, -110), new Vector2(390, 85));
        register = UIKit.NewButton(panel, "CREATE ACCOUNT", () => Submit(true), UIKit.ButtonColor, 36);
        UIKit.Place((RectTransform)register.transform, Vector2.one * .5f, Vector2.one * .5f,
            new Vector2(205, -110), new Vector2(390, 85));
        status = UIKit.NewText(panel, "New account: 3-20 character username; password 8-30 characters with uppercase, lowercase, number and symbol.",
            27, TextAnchor.MiddleCenter, UIKit.Muted);
        Place(status.rectTransform, -245, 1000, 150);
    }

    static void Place(RectTransform rect, float y, float w, float h) =>
        UIKit.Place(rect, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, y), new Vector2(w, h));

    static InputField Field(Transform parent, string hint, float y, bool secret)
    {
        Image background = UIKit.NewImage(hint, parent, UIKit.Card);
        Place(background.rectTransform, y, 800, 80);
        var field = background.gameObject.AddComponent<InputField>();
        Text value = UIKit.NewText(background.transform, "", 36, TextAnchor.MiddleLeft, Color.white);
        UIKit.Stretch(value.rectTransform, 20, 8, 20, 8);
        Text placeholder = UIKit.NewText(background.transform, hint, 36, TextAnchor.MiddleLeft, UIKit.Muted);
        UIKit.Stretch(placeholder.rectTransform, 20, 8, 20, 8);
        field.textComponent = value;
        field.placeholder = placeholder;
        field.targetGraphic = background;
        field.contentType = secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
        field.characterLimit = secret ? 30 : 20;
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
            SceneFlow.ShowMainMenu();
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
