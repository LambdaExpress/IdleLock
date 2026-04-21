using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private LinearLayout CreatePanel(Color color, int elevationDp)
    {
        var panel = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical,
            Background = CreateRoundRect(color, 8)
        };
        panel.SetPadding(Dp(24), Dp(24), Dp(24), Dp(24));
        panel.Elevation = Dp(elevationDp);
        return panel;
    }

    private TextView AddPermissionRow(
        LinearLayout panel,
        int titleResourceId,
        int helperResourceId,
        int initialStatusResourceId,
        out TextView actionButton,
        Action action)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);

        var copy = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        copy.AddView(CreateText(GetString(titleResourceId), 16, TextColor, bold: true));
        copy.AddView(CreateText(GetString(helperResourceId), 14, MutedTextColor), LayoutParams(top: 2));

        var status = CreateText(GetString(initialStatusResourceId), 14, PrimaryColor, bold: true);
        copy.AddView(status, LayoutParams(top: 4));

        row.AddView(copy, LayoutParams(width: 0, right: 12, weight: 1));
        actionButton = CreateSmallActionButton(GetString(Resource.String.action_enable_permission), action);
        row.AddView(actionButton, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        panel.AddView(row, LayoutParams(top: 16));
        return status;
    }

    private void AddToggleRow(LinearLayout panel, int titleResourceId, int helperResourceId, FrameLayout toggle, int top)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);

        var copy = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        copy.AddView(CreateText(GetString(titleResourceId), 16, TextColor, bold: true));
        copy.AddView(CreateText(GetString(helperResourceId), 14, MutedTextColor), LayoutParams(top: 2));

        row.AddView(copy, LayoutParams(width: 0, right: 16, weight: 1));
        row.AddView(toggle, LayoutParams(width: Dp(48), height: Dp(24)));

        panel.AddView(row, LayoutParams(top: top));
    }

    private EditText AddNumberField(LinearLayout panel, int top)
    {
        var group = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        group.AddView(CreateText(GetString(Resource.String.setting_timeout_title), 16, TextColor, bold: true), LayoutParams(bottom: 8));

        var input = CreateInput(GetString(Resource.String.setting_timeout_hint), InputTypes.ClassNumber, 18, bold: true);
        input.SetMinHeight(Dp(56));
        input.SetSingleLine(true);
        input.TextChanged += (_, _) => AutoSaveAfterInputChanged();
        input.FocusChange += (_, args) =>
        {
            if (!args.HasFocus)
            {
                TrySaveCurrentSettings(showValidationErrors: true);
            }
        };
        group.AddView(input);

        panel.AddView(group, LayoutParams(top: top));
        return input;
    }

    private LinearLayout AddBlockListField(LinearLayout panel, int top)
    {
        var group = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        group.AddView(CreateText(GetString(Resource.String.setting_blocklist_title), 14, MutedTextColor, bold: true), LayoutParams(bottom: 8));
        group.AddView(CreateText(GetString(Resource.String.setting_blocklist_helper), 13, MutedTextColor), LayoutParams(bottom: 10));

        var list = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        group.AddView(list);

        var actionRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        actionRow.SetGravity(GravityFlags.CenterVertical);
        actionRow.AddView(CreateSmallActionButton(GetString(Resource.String.action_select_media_apps), ShowMediaAppPicker), LayoutParams(width: ViewGroup.LayoutParams.WrapContent));
        group.AddView(actionRow, LayoutParams(top: 10));

        panel.AddView(group, LayoutParams(top: top));
        return list;
    }

    private TextView AddDiagnosticRow(LinearLayout panel, int labelResourceId, bool primaryValue = false, bool monoValue = false, bool smallValue = false)
    {
        var wrapper = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(0, 0, 0, Dp(8));

        row.AddView(CreateText(GetString(labelResourceId), 14, MutedTextColor, bold: true), LayoutParams(width: 0, right: 12, weight: 1));

        var value = CreateText(string.Empty, smallValue ? 12 : 14, primaryValue ? PrimaryColor : TextColor, bold: !monoValue);
        value.Gravity = GravityFlags.End;
        value.SetSingleLine(true);
        value.Ellipsize = TextUtils.TruncateAt.End;
        if (monoValue)
        {
            value.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
        }

        row.AddView(value, LayoutParams(width: 0, weight: 1));
        wrapper.AddView(row);
        AddDivider(wrapper, top: 0, bottom: 0);

        panel.AddView(wrapper, LayoutParams(top: 14));
        return value;
    }

    private void AddTimelineEvent(
        LinearLayout panel,
        int titleResourceId,
        out TextView timeText,
        out TextView detailText,
        bool primaryDot = false,
        bool addDivider = true)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };

        var marker = new FrameLayout(this);
        marker.AddView(CreateTimelineDot(primaryDot), new FrameLayout.LayoutParams(Dp(10), Dp(10))
        {
            Gravity = GravityFlags.Top | GravityFlags.CenterHorizontal,
            TopMargin = Dp(6)
        });
        row.AddView(marker, LayoutParams(width: Dp(22), right: 8));

        var copy = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        var titleRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        titleRow.SetGravity(GravityFlags.CenterVertical);
        titleRow.AddView(CreateText(GetString(titleResourceId), 14, TextColor, bold: true), LayoutParams(width: 0, right: 8, weight: 1));

        timeText = CreateText(string.Empty, 12, MutedTextColor);
        timeText.Gravity = GravityFlags.End;
        timeText.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
        titleRow.AddView(timeText, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        copy.AddView(titleRow);

        detailText = CreateText(string.Empty, 13, MutedTextColor);
        detailText.SetSingleLine(true);
        detailText.Ellipsize = TextUtils.TruncateAt.End;
        copy.AddView(detailText, LayoutParams(top: 2));

        row.AddView(copy, LayoutParams(width: 0, weight: 1));
        panel.AddView(row, LayoutParams(top: 16));

        if (addDivider)
        {
            AddDivider(panel, top: 14, bottom: 0);
        }
    }

    private LinearLayout CreateMonitoringPill()
    {
        var pill = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(PrimaryContainerColor, 12)
        };
        pill.SetGravity(GravityFlags.CenterVertical);
        pill.SetPadding(Dp(12), Dp(4), Dp(12), Dp(4));
        pill.Elevation = Dp(2);

        _monitoringStatusDot = new View(this)
        {
            Background = CreateRoundRect(PrimaryColor, 999)
        };
        pill.AddView(_monitoringStatusDot, LayoutParams(width: Dp(8), height: Dp(8), right: 6));

        _monitoringStatusText = CreateText(GetString(Resource.String.status_monitoring), 14, OnPrimaryContainerColor, bold: true);
        pill.AddView(_monitoringStatusText);

        return pill;
    }

    private LinearLayout CreateStaticPill(string text)
    {
        var pill = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(PrimaryContainerColor, 12)
        };
        pill.SetGravity(GravityFlags.CenterVertical);
        pill.SetPadding(Dp(12), Dp(4), Dp(12), Dp(4));
        pill.Elevation = Dp(2);
        pill.AddView(CreateText(text, 14, OnPrimaryContainerColor, bold: true));
        return pill;
    }

    private View CreateTimelineDot(bool primary)
    {
        return new View(this)
        {
            Background = CreateRoundRect(primary ? PrimaryColor : OutlineColor, 999)
        };
    }

    private FrameLayout CreateToggle(Action toggleAction, out View knob)
    {
        var track = new FrameLayout(this)
        {
            Background = CreateRoundRect(SurfaceContainerHighColor, 12),
            Clickable = true
        };
        track.Click += (_, _) => toggleAction();

        knob = new View(this)
        {
            Background = CreateRoundRect(OutlineColor, 999)
        };
        track.AddView(knob, ToggleKnobParams(false));

        return track;
    }

    private void ApplyToggle(FrameLayout? track, View? knob, bool enabled)
    {
        if (track is null || knob is null)
        {
            return;
        }

        track.Background = CreateRoundRect(enabled ? PrimaryColor : SurfaceContainerHighColor, 12);
        knob.Background = CreateRoundRect(enabled ? Color.White : OutlineColor, 999);
        knob.LayoutParameters = ToggleKnobParams(enabled);
    }

    private EditText CreateInput(string hint, InputTypes inputType, float textSize, bool bold)
    {
        var input = new EditText(this)
        {
            Hint = hint,
            InputType = inputType,
            TextSize = textSize,
            Background = CreateRoundRect(SurfaceContainerHighColor, 8)
        };
        input.SetTextColor(TextColor);
        input.SetHintTextColor(MutedTextColor);
        input.SetPadding(Dp(16), Dp(12), Dp(16), Dp(12));
        if (bold)
        {
            input.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        }

        return input;
    }

    private TextView CreateSmallActionButton(string text, Action action)
    {
        var button = CreateText(text, 14, OnSecondaryContainerColor, bold: true);
        button.Gravity = GravityFlags.Center;
        button.SetPadding(Dp(16), Dp(8), Dp(16), Dp(8));
        button.Background = CreateRoundRect(SecondaryContainerColor, 8);
        button.Clickable = true;
        button.Click += (_, _) => action();
        return button;
    }

    private FrameLayout CreateIconButton(int drawableResourceId, Color color)
    {
        var button = new FrameLayout(this)
        {
            Background = CreateRoundRect(Color.Transparent, 999),
            Clickable = true
        };

        var icon = CreateIcon(drawableResourceId, color, 24);
        var iconParams = new FrameLayout.LayoutParams(Dp(24), Dp(24))
        {
            Gravity = GravityFlags.Center
        };
        button.AddView(icon, iconParams);
        return button;
    }

    private ImageView CreateIcon(int drawableResourceId, Color color, int sizeDp)
    {
        var icon = new ImageView(this);
        icon.SetImageResource(drawableResourceId);
        icon.SetColorFilter(color);
        icon.SetAdjustViewBounds(true);
        icon.LayoutParameters = LayoutParams(width: Dp(sizeDp), height: Dp(sizeDp));
        return icon;
    }

    private TextView CreateSectionLabel(string text, Color color)
    {
        return CreateText(text.ToUpperInvariant(), 14, color, bold: true, letterSpacing: 0.12f);
    }

    private TextView CreateText(string text, float sizeSp, Color color, bool bold = false, float letterSpacing = 0)
    {
        var textView = new TextView(this)
        {
            Text = text,
            TextSize = sizeSp,
            LetterSpacing = letterSpacing
        };
        textView.SetTextColor(color);
        textView.SetLineSpacing(0, 1.15f);
        if (bold)
        {
            textView.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        }

        return textView;
    }

    private void AddDivider(LinearLayout root, int top, int bottom)
    {
        var divider = new View(this);
        divider.SetBackgroundColor(SurfaceContainerColor);
        root.AddView(divider, LayoutParams(top: top, bottom: bottom, height: Dp(1)));
    }

    private GradientDrawable CreateRoundRect(Color color, int radiusDp)
    {
        var drawable = new GradientDrawable();
        drawable.SetColor(color);
        drawable.SetCornerRadius(Dp(radiusDp));
        return drawable;
    }

    private GradientDrawable CreateTopRoundRect(Color color, int radiusDp)
    {
        var radius = Dp(radiusDp);
        var drawable = new GradientDrawable();
        drawable.SetColor(color);
        drawable.SetCornerRadii(new float[] { radius, radius, radius, radius, 0, 0, 0, 0 });
        return drawable;
    }

    private LinearLayout.LayoutParams LayoutParams(
        int top = 0,
        int bottom = 0,
        int left = 0,
        int right = 0,
        int width = ViewGroup.LayoutParams.MatchParent,
        int height = ViewGroup.LayoutParams.WrapContent,
        float weight = 0)
    {
        var layoutParams = new LinearLayout.LayoutParams(width, height)
        {
            Weight = weight
        };
        layoutParams.SetMargins(Dp(left), Dp(top), Dp(right), Dp(bottom));
        return layoutParams;
    }

    private FrameLayout.LayoutParams MatchFrameLayoutParams(
        int width = ViewGroup.LayoutParams.MatchParent,
        int height = ViewGroup.LayoutParams.MatchParent)
    {
        return new FrameLayout.LayoutParams(width, height);
    }

    private FrameLayout.LayoutParams ToggleKnobParams(bool enabled)
    {
        return new FrameLayout.LayoutParams(Dp(20), Dp(20))
        {
            Gravity = GravityFlags.CenterVertical | GravityFlags.Start,
            LeftMargin = enabled ? Dp(26) : Dp(2)
        };
    }

    private int Dp(int value)
    {
        return (int)Math.Round(value * Resources!.DisplayMetrics!.Density);
    }

    private void ShowMessage(string message)
    {
        Toast.MakeText(this, message, ToastLength.Short)?.Show();
    }

    private void HideKeyboard()
    {
        var inputMethodManager = GetSystemService(InputMethodService) as InputMethodManager;
        inputMethodManager?.HideSoftInputFromWindow(CurrentFocus?.WindowToken, HideSoftInputFlags.None);
    }

    private void ShowKeyboard(View view)
    {
        view.RequestFocus();
        var inputMethodManager = GetSystemService(InputMethodService) as InputMethodManager;
        inputMethodManager?.ShowSoftInput(view, ShowFlags.Implicit);
    }
}
