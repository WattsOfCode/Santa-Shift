using System.Numerics;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;

namespace SantaShift.Tests.Rules;

/// <summary>Playing with fingers: which thumb does what, where the buttons are on phones of every shape, and what the words say there.</summary>
public class TouchTests
{
    /// <summary>A phone's screen in the interface's coordinates, from its size and safe edges in points (as GameApp works it out).</summary>
    private static TouchGlass Phone(float w = 844, float h = 390, float side = 47, float bottom = 21, bool leftHanded = false)
    {
        float scale = MathF.Min(w / 960, h / 540), x = (w - 960 * scale) / 2, y = (h - 540 * scale) / 2;
        return new TouchGlass((side - x) / scale, -y / scale, (w - side - x) / scale, (h - bottom - y) / scale, 1 / scale, leftHanded);
    }

    private static TouchPad Pad(TouchScene scene, TouchGlass? glass = null, IReadOnlyList<string>? parts = null)
    {
        var pad = new TouchPad();
        pad.Show(new TouchPlan(scene, Parts: parts), glass ?? Phone());
        pad.BeginFrame(1); // it has been up for a while
        return pad;
    }

    private static Vector2 At(TouchPad pad, TouchButton button) => pad.Spots.Where(s => s.Button == button && s.Shown).Select(s => new Vector2(s.X, s.Y)).Single();

    private static List<TouchButton> Presses(TouchPad pad)
    {
        var all = new List<TouchButton>();
        while (pad.TakePress(out var button)) all.Add(button);
        return all;
    }

    // ================================================================ thumbs

    [Fact]
    public void The_left_thumb_lands_anywhere_on_its_side_and_walks()
    {
        var pad = Pad(TouchScene.Walk);
        var thumb = new Vector2(150, 300);
        pad.Down(1, thumb);
        Assert.Equal(Vector2.Zero, pad.Stick); // where it lands is the middle

        float r = TouchLayout.StickRadius(pad.Glass);
        pad.Move(1, thumb + new Vector2(0, -r));
        Assert.Equal(0, pad.Stick.X, 3);
        Assert.Equal(-1, pad.Stick.Y, 3); // away from the player
        pad.Move(1, thumb + new Vector2(r * 0.35f, 0));
        Assert.InRange(pad.Stick.X, 0.2f, 0.8f); // a small push is a slow walk

        pad.Up(1);
        Assert.Equal(Vector2.Zero, pad.Stick);
    }

    [Fact]
    public void Pushing_past_the_ring_runs_until_the_thumb_eases_back()
    {
        var pad = Pad(TouchScene.Walk);
        var thumb = new Vector2(150, 300);
        float r = TouchLayout.StickRadius(pad.Glass);
        pad.Down(1, thumb);
        pad.Move(1, thumb + new Vector2(r * 0.95f, 0));
        Assert.False(pad.Running);
        pad.Move(1, thumb + new Vector2(r * 1.2f, 0));
        Assert.True(pad.Running);
        pad.Move(1, thumb + new Vector2(r, 0));
        Assert.True(pad.Running); // a thumb on the ring itself doesn't flicker between the two
        pad.Move(1, thumb + new Vector2(r * 0.7f, 0));
        Assert.False(pad.Running);
    }

    [Fact]
    public void A_thumb_that_trembles_keeps_walking_straight()
    {
        var pad = Pad(TouchScene.Walk);
        var thumb = new Vector2(150, 300);
        float r = TouchLayout.StickRadius(pad.Glass);
        pad.Down(1, thumb);
        pad.Move(1, thumb + new Vector2(r * 0.8f, 0));
        var straight = pad.Stick;
        pad.Move(1, thumb + new Vector2(r * 0.8f, r * 0.03f));
        Assert.Equal(straight, pad.Stick);
    }

    [Fact]
    public void Dragged_a_long_way_the_stick_comes_along_so_turning_back_is_quick()
    {
        var pad = Pad(TouchScene.Walk);
        float r = TouchLayout.StickRadius(pad.Glass);
        pad.Down(1, new(100, 300));
        pad.Move(1, new(100 + r * 4, 300));
        pad.Move(1, new(100 + r * 4 - r * 2.4f, 300));
        Assert.Equal(-1, pad.Stick.X, 3);
    }

    [Fact]
    public void Each_finger_keeps_its_own_job()
    {
        var pad = Pad(TouchScene.Walk);
        float r = TouchLayout.StickRadius(pad.Glass);
        pad.Down(1, new(120, 330));
        pad.Move(1, new(120, 330 - r));
        pad.Down(2, new(700, 250));
        pad.Move(2, new(700 + 50 * pad.Glass.Point, 250)); // 50 points to the right
        pad.Down(3, At(pad, TouchButton.Use));

        Assert.Equal(-1, pad.Stick.Y, 3);
        Assert.Equal(50, pad.Look.X, 2);
        Assert.Equal([TouchButton.Use], Presses(pad));

        // The looking thumb may wander over to the stick's side and still only looks.
        pad.BeginFrame();
        pad.Move(2, new(100, 250));
        Assert.True(pad.Look.X < 0);
        Assert.Equal(-1, pad.Stick.Y, 3);
    }

    [Fact]
    public void A_button_is_held_until_its_finger_lifts_and_forgives_a_near_miss()
    {
        var pad = Pad(TouchScene.Sled);
        var drift = pad.Spots.Single(s => s.Button == TouchButton.Drift);
        pad.Down(1, new(drift.X, drift.Y - drift.R - 6 * pad.Glass.Point)); // six points above it
        Assert.True(pad.IsDown(TouchButton.Drift));
        pad.Move(1, new(400, 200));
        Assert.True(pad.IsDown(TouchButton.Drift));
        pad.Up(1);
        Assert.False(pad.IsDown(TouchButton.Drift));
    }

    [Fact]
    public void The_throwing_thumb_can_aim_as_well()
    {
        var pad = Pad(TouchScene.Range);
        var throwing = At(pad, TouchButton.Throw);
        pad.Down(1, throwing);
        pad.Move(1, throwing + new Vector2(-20 * pad.Glass.Point, 0));
        Assert.True(pad.IsDown(TouchButton.Throw));
        Assert.Equal(-20, pad.Look.X, 2);
        pad.Up(1);
        Assert.False(pad.IsDown(TouchButton.Throw)); // and away it goes
    }

    [Fact]
    public void While_baking_a_tap_anywhere_counts()
    {
        var pad = Pad(TouchScene.Bake);
        pad.Down(1, new(300, 250));
        Assert.Equal([TouchButton.Use], Presses(pad));
    }

    [Fact]
    public void In_a_menu_a_tap_is_a_click_where_it_lands()
    {
        var pad = Pad(TouchScene.Tap);
        pad.Down(1, new(200, 210));
        Assert.True(pad.Tapped);
        Assert.Equal(new Vector2(200, 210), pad.Pointer);
        pad.BeginFrame();
        pad.Move(1, new(260, 210)); // dragging a slider
        Assert.False(pad.Tapped);
        Assert.True(pad.Pointing);
        Assert.Equal(260, pad.Pointer.X);
        pad.Up(1);
        Assert.False(pad.Pointing);
        Assert.Empty(Presses(pad));
    }

    [Fact]
    public void Opening_a_panel_stops_the_elf_and_the_finger_that_opened_it_clicks_nothing()
    {
        var pad = Pad(TouchScene.Walk);
        pad.Down(1, new(120, 330));
        pad.Move(1, new(120, 200));
        pad.Down(2, At(pad, TouchButton.Use));
        Presses(pad);

        pad.Show(new TouchPlan(TouchScene.Tap), pad.Glass);
        pad.BeginFrame();
        Assert.Equal(Vector2.Zero, pad.Stick);
        pad.Up(2);
        Assert.False(pad.Tapped);
    }

    [Fact]
    public void Coming_back_from_another_app_nothing_is_held()
    {
        var pad = Pad(TouchScene.Walk);
        pad.Down(1, new(120, 330));
        pad.Move(1, new(120, 200));
        pad.Down(2, At(pad, TouchButton.Use));
        pad.LiftAll();
        Assert.Equal(Vector2.Zero, pad.Stick);
        Assert.False(pad.IsDown(TouchButton.Use));
        Assert.Empty(Presses(pad));
        pad.Move(1, new(120, 100)); // a late word from a finger that is gone
        Assert.Equal(Vector2.Zero, pad.Stick);
    }

    [Fact]
    public void The_top_left_corner_pauses_wherever_there_is_play()
    {
        foreach (var scene in Enum.GetValues<TouchScene>())
        {
            var pad = Pad(scene, parts: ["Red", "Green", "White", "Gold"]);
            pad.Down(1, new(80, 40));
            Assert.Equal(scene == TouchScene.Tap ? [] : [TouchButton.Pause], Presses(pad));
        }
    }

    [Fact]
    public void The_prompt_can_be_tapped_instead_of_the_use_button()
    {
        var pad = Pad(TouchScene.Walk);
        pad.Down(1, new(480, 512));
        Assert.Equal([TouchButton.Use], Presses(pad));
    }

    [Fact]
    public void For_the_left_handed_the_sides_are_swapped()
    {
        var pad = Pad(TouchScene.Walk, Phone(leftHanded: true));
        Assert.True(At(pad, TouchButton.Use).X < 480);
        Assert.True(TouchLayout.StickHome(pad.Glass).X > 480);
        pad.Down(1, new(800, 330));
        pad.Move(1, new(800, 200));
        Assert.Equal(-1, pad.Stick.Y, 3);
    }

    // ================================================================ where everything is

    public static TheoryData<string, float, float, float, float> Screens => new()
    {
        { "iPhone 15", 852, 393, 59, 21 },
        { "iPhone 15 in Safari, with its bars", 734, 343, 0, 21 },
        { "iPhone SE", 667, 375, 0, 0 },
        { "iPhone SE in Safari, with its bars", 667, 331, 0, 0 },
        { "a long Android phone", 915, 412, 32, 0 },
        { "a small Android phone in Chrome, with its bars", 640, 300, 0, 0 },
        { "iPad", 1024, 768, 0, 20 },
        { "a big tablet", 1280, 800, 0, 0 },
    };

    [Theory]
    [MemberData(nameof(Screens))]
    public void Buttons_fit_every_screen(string which, float w, float h, float side, float bottom)
    {
        foreach (bool left in new[] { false, true })
            foreach (var scene in Enum.GetValues<TouchScene>())
                foreach (var parts in new string[][] { ["Wheels", "Boiler", "Cab", "Big Wheels"], ["Mast", "Sail", "Hull"], ["", "Body", "", "Head"] })
                {
                    var glass = Phone(w, h, side, bottom, left);
                    var spots = TouchLayout.Buttons(new TouchPlan(scene, Parts: parts), glass).Where(s => s.Shown).ToList();
                    if (TouchLayout.HasStick(scene))
                    {
                        var home = TouchLayout.StickHome(glass);
                        spots.Add(new TouchSpot(TouchButton.Pause, home.X, home.Y, TouchLayout.StickRadius(glass)));
                    }
                    foreach (var s in spots)
                    {
                        string where = $"{which}, {scene}, {s.Button}";
                        Assert.True(s.X - s.R >= glass.Left && s.X + s.R <= glass.Right, where + ": clear of the notch and the edges");
                        Assert.True(s.Y + s.R <= 486 && s.Y - s.R >= 110, where + ": clear of the bands along the top and bottom");
                        Assert.True(s.R * 2 / glass.Point >= 42, where + ": big enough for a finger");
                        foreach (var other in spots)
                            if (other != s) Assert.True(Vector2.Distance(new(s.X, s.Y), new(other.X, other.Y)) >= s.R + other.R, where + " overlaps " + other.Button);
                    }
                }
    }

    [Fact]
    public void Parts_with_no_name_have_no_button()
    {
        var pad = Pad(TouchScene.Work, parts: ["Wheels", "", "Cab", "Big Wheels"]);
        Assert.Equal([TouchButton.Part1, TouchButton.Part3, TouchButton.Part4], pad.Spots.Where(s => s.Button >= TouchButton.Part1).Select(s => s.Button));
    }

    [Fact]
    public void Tapping_a_part_presses_its_key()
    {
        var pad = Pad(TouchScene.Work, parts: ["Wheels", "Boiler", "Cab"]);
        pad.Down(1, At(pad, TouchButton.Part2));
        pad.Down(2, At(pad, TouchButton.Part3));
        Assert.Equal([TouchButton.Part2, TouchButton.Part3], Presses(pad));
        pad.Down(3, new(480, 260)); // the loose piece itself, on the bench
        Assert.True(pad.Tapped);
    }

    [Fact]
    public void A_double_tap_on_use_doesnt_hammer_on_the_part_that_comes_up_under_it()
    {
        var pad = Pad(TouchScene.Walk);
        var use = At(pad, TouchButton.Use);
        pad.Down(1, use);
        pad.Up(1);
        Presses(pad);
        pad.Show(new TouchPlan(TouchScene.Work, Parts: ["Wheels", "Boiler", "Cab", "Big Wheels"]), pad.Glass);
        for (int i = 0; i < 9; i++) pad.BeginFrame(); // 0.15 s
        pad.Down(1, use);
        pad.Up(1);
        Assert.Empty(Presses(pad));
        for (int i = 0; i < 12; i++) pad.BeginFrame();
        pad.Down(1, use);
        Assert.Equal([TouchButton.Part4], Presses(pad));
    }

    // ================================================================ stopping work with a button

    [Fact]
    public void Stopping_at_the_bench_keeps_the_kit()
    {
        var sim = new Simulation(TestContent.Create(variants: true), GameMode.Standard);
        sim.Use("kits_train");
        sim.Use("bench");
        sim.PressPart(1);
        for (int i = 0; i < 20; i++) sim.Step(PlayerCommand.None);
        sim.Step(new PlayerCommand(0, 0, false, Cancel: true));
        Assert.Null(sim.State.Assembly);
        Assert.Equal(ItemStage.Kit, sim.State.CarriedItem!.Stage);
        Assert.Equal(0, sim.State.CarriedItem.PartsPlaced);
    }

    [Fact]
    public void Stopping_at_the_ribbon_table_keeps_the_toy()
    {
        var sim = new Simulation(TestContent.Create(tuning: new Tuning { RibbonColors = [new() { Id = "red", Name = "Red" }] }), GameMode.Standard);
        sim.MakeToy("train");
        sim.Use("ribbon");
        Assert.NotNull(sim.State.RibbonPick);
        sim.Step(new PlayerCommand(0, 0, false, Cancel: true));
        Assert.Null(sim.State.RibbonPick);
        Assert.False(sim.State.CarriedItem!.HasRibbon);
    }

    // ================================================================ what the words say

    [Fact]
    public void Messages_have_words_of_their_own_for_a_phone()
    {
        var book = new DialogueBook { Messages = new() { ["go"] = "[use]  Go to {0}", ["go_touch"] = "Tap to go to {0}", ["stop"] = "Stop" } };
        Assert.Equal("[use]  Go to bed", book.Message("go", "bed"));
        book.Touch = true;
        Assert.Equal("Tap to go to bed", book.Message("go", "bed"));
        Assert.Equal("Stop", book.Message("stop"));
        Assert.Equal("nothing", book.Message("nothing"));
    }

    [Fact]
    public void Shipped_words_for_a_phone_belong_to_a_message_and_name_no_keys()
    {
        var book = ContentLoader.LoadFromDirectory(Path.Combine(AppContext.BaseDirectory, "data")).Dialogue;
        var touch = book.Messages.Where(m => m.Key.EndsWith("_touch")).ToList();
        Assert.NotEmpty(touch);
        foreach (var (key, text) in touch)
        {
            Assert.True(book.Messages.ContainsKey(key[..^"_touch".Length]), key + " is the phone's version of no message");
            foreach (var word in new[] { "[use]", "press", "click", "key", "mouse", "move to" })
                Assert.DoesNotContain(word, text, StringComparison.OrdinalIgnoreCase);
        }
        // And the other way round: a message about keys and mice needs one.
        foreach (var (key, text) in book.Messages.Where(m => !m.Key.EndsWith("_touch") && m.Key != "guide_touchpad"))
            if (new[] { "press", "click", "mouse", "move to " }.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)))
                Assert.True(book.Messages.ContainsKey(key + "_touch"), $"{key} tells a phone's player: {text}");
    }

    // ================================================================ a picture the phone can keep up with

    private static bool Seconds(GraphicsEase ease, Settings settings, int shown, int seconds)
    {
        bool changed = false;
        for (int i = 0; i < seconds; i++) changed |= ease.Second(shown, settings);
        return changed;
    }

    [Fact]
    public void A_phone_that_keeps_up_keeps_its_picture()
    {
        var (ease, settings) = (new GraphicsEase(), Settings.ForPhone());
        Assert.False(Seconds(ease, settings, 58, 60));
        Seconds(ease, settings, 20, GraphicsEase.SecondsToBeSure - 1); // a stutter
        Assert.False(Seconds(ease, settings, 58, 5));
        Assert.Equal(GraphicsQuality.Medium, settings.Graphics);
    }

    [Fact]
    public void A_slow_phone_gets_a_lighter_picture_a_notch_at_a_time()
    {
        var (ease, settings) = (new GraphicsEase(), Settings.ForPhone());
        Assert.True(Seconds(ease, settings, 24, GraphicsEase.SecondsToBeSure));
        Assert.Equal((GraphicsQuality.Low, 0.7f), (settings.Graphics, settings.RenderScale));
        Assert.True(Seconds(ease, settings, 32, 1 + GraphicsEase.SecondsToBeSure + GraphicsEase.SecondsToBeSure)); // better, but not enough
        Assert.Equal(0.55f, settings.RenderScale, 3);
        Assert.False(Seconds(ease, settings, 50, 60)); // that will do
        Assert.Equal(0.55f, settings.RenderScale, 3);
    }

    [Fact]
    public void When_a_lighter_picture_is_no_faster_the_old_one_comes_back_for_good()
    {
        var (ease, settings) = (new GraphicsEase(), Settings.ForPhone());
        Seconds(ease, settings, 30, GraphicsEase.SecondsToBeSure); // a phone saving its battery shows 30 whatever happens
        Assert.Equal(GraphicsQuality.Low, settings.Graphics);
        Assert.True(Seconds(ease, settings, 30, 1 + GraphicsEase.SecondsToBeSure));
        Assert.Equal((GraphicsQuality.Medium, 0.7f), (settings.Graphics, settings.RenderScale));
        Assert.False(Seconds(ease, settings, 30, 60));
    }

    [Fact]
    public void A_picture_chosen_by_hand_is_left_alone()
    {
        var settings = Settings.ForPhone();
        settings.AutoGraphics = false;
        Assert.False(Seconds(new GraphicsEase(), settings, 15, 60));
        Assert.False(Seconds(new GraphicsEase(), new Settings(), 15, 60)); // and so is a computer's
    }

    [Fact]
    public void Phone_settings_are_in_range_and_a_silly_look_speed_is_put_right()
    {
        var phone = Settings.ForPhone();
        phone.Clamp();
        Assert.Equal((GraphicsQuality.Medium, 0.7f, true), (phone.Graphics, phone.RenderScale, phone.AutoGraphics));
        Assert.Equal(3f, new Settings { TouchSensitivity = 40 }.Clamp().TouchSensitivity);
        Assert.Equal(1f, new Settings { TouchSensitivity = float.NaN }.Clamp().TouchSensitivity);
    }
}
