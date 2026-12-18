## Summary
Briefly describe what this PR adds or fixes.

## Related Issue
Closes #(issue number)

## Checklist
- [ ] Pure gameplay logic remains decoupled from `MonoBehaviour` where applicable.
- [ ] All static C# event subscriptions are properly unsubscribed in `OnDisable()`.
- [ ] All **20** EditMode NUnit test suites in `Assets/Tests/EditMode/` pass.
- [ ] No real OAuth credentials (`google_oauth.json`) or build artifacts are included.
- [ ] Tested in Unity `6000.6.0f1` (`SampleScene.unity`, 16:9 aspect ratio).
