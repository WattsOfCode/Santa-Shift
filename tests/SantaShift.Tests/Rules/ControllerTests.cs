using SantaShift.Core.Models;

namespace SantaShift.Tests.Rules;

public class ControllerTests
{
    [Theory]
    [InlineData("Pro Controller (STANDARD GAMEPAD Vendor: 057e Product: 2009)", ControllerLayout.Nintendo)] // Chrome, Edge
    [InlineData("057e-2009-Pro Controller", ControllerLayout.Nintendo)] // Firefox
    [InlineData("Nintendo Switch Pro Controller", ControllerLayout.Nintendo)] // desktop
    [InlineData("57e-2069-Pro Controller", ControllerLayout.Nintendo)] // Switch 2 Pro Controller, Firefox on a Mac
    [InlineData("Joy-Con L+R (STANDARD GAMEPAD Vendor: 057e Product: 200e)", ControllerLayout.Nintendo)]
    [InlineData("Xbox 360 Controller (XInput STANDARD GAMEPAD)", ControllerLayout.Xbox)]
    [InlineData("Xbox Wireless Controller", ControllerLayout.Xbox)]
    [InlineData("", ControllerLayout.Xbox)]
    [InlineData(null, ControllerLayout.Xbox)]
    public void Knows_a_Switch_controller_by_its_name(string? name, ControllerLayout expected) =>
        Assert.Equal(expected, GamepadInfo.LayoutFor(name));

    [Theory]
    [InlineData("RightFaceDown", "A", "B")]
    [InlineData("RightFaceRight", "B", "A")]
    [InlineData("RightFaceLeft", "X", "Y")]
    [InlineData("RightFaceUp", "Y", "X")]
    [InlineData("LeftTrigger1", "LB", "L")]
    [InlineData("RightTrigger2", "RT", "ZR")]
    [InlineData("MiddleRight", "Start", "Plus")]
    [InlineData("LeftFaceUp", "D-Up", "D-Up")]
    [InlineData("LeftThumb", "L-Stick", "L-Stick")]
    [InlineData("", "-", "-")]
    public void Names_buttons_as_printed_on_the_pad(string button, string xbox, string nintendo)
    {
        Assert.Equal(xbox, GamepadInfo.ButtonName(button, ControllerLayout.Xbox));
        Assert.Equal(nintendo, GamepadInfo.ButtonName(button, ControllerLayout.Nintendo));
    }

    [Fact]
    public void Every_default_binding_has_a_name_on_both_layouts()
    {
        foreach (var button in ControlBindings.Defaults().Pad.Values)
            foreach (var layout in Enum.GetValues<ControllerLayout>())
                Assert.NotEqual(button, GamepadInfo.ButtonName(button, layout));
    }

    private static bool[] Pads(params int[] on) => Enumerable.Range(0, 4).Select(on.Contains).ToArray();

    [Fact]
    public void With_nothing_touched_the_first_connected_pad_is_read() =>
        Assert.Equal(1, GamepadInfo.ChoosePad(-1, Pads(1, 2), Pads()));

    [Fact]
    public void A_pad_the_player_touches_is_read_even_when_a_silent_device_comes_first() =>
        Assert.Equal(2, GamepadInfo.ChoosePad(0, Pads(0, 2), Pads(2)));

    [Fact]
    public void The_chosen_pad_stays_chosen_while_idle() =>
        Assert.Equal(2, GamepadInfo.ChoosePad(2, Pads(0, 2), Pads()));

    [Fact]
    public void The_chosen_pad_keeps_the_game_while_it_is_in_use() =>
        Assert.Equal(2, GamepadInfo.ChoosePad(2, Pads(0, 2), Pads(0, 2)));

    [Fact]
    public void A_pad_that_disconnects_hands_over_to_another() =>
        Assert.Equal(0, GamepadInfo.ChoosePad(2, Pads(0), Pads()));

    [Fact]
    public void No_pad_connected_means_none() =>
        Assert.Equal(-1, GamepadInfo.ChoosePad(1, Pads(), Pads()));
}
