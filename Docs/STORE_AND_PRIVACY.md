# Store and privacy rules to verify

**This is a checklist, not legal advice, and it does not say the app complies.** Read December 2026. Check each rule again before release.

## How the app is built now

No ads, purchases, accounts, links, chat, analytics, location or microphone. Saves stay on the device. Android cloud backup and
copying to a new phone are turned off, and the app has no internet permission.
**To verify in every release build:** the final permission list. Run `aapt2 dump permissions` on the file.

## Google Play

- [ ] Target Android 16 (API 36) or higher for new apps, since 31 August 2026. [Source](https://developer.android.com/google/play/requirements/target-sdk)
- [ ] Follow the [Families policy](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en): suitable content, no advertising ID or device identifiers sent, no location, only SDKs approved for children's services.
- [ ] Fill in Target audience, content rating and Data safety. The Data safety form and a privacy policy link are needed even when no data is collected. [Source](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en)
- [ ] Build an AAB for the store with **Sheeko > Build store bundle**, signed with your own key.
- [ ] VERIFY whether your developer account must run a closed test before release.

## Apple Kids Category (later)

- [ ] [Guideline 1.3](https://developer.apple.com/app-store/review/guidelines/): no links or purchases outside a parental gate. No personal or device information sent to third parties. No third-party analytics or ads.
- [ ] Guideline 5.1.1: a privacy policy link in App Store Connect **and inside the app**. In the app, put it behind the parental gate.
- [ ] Guideline 2.3.8: "For Kids" and "For Children" in the store text are reserved for the Kids Category.

## COPPA (United States)

- [ ] The amended rule's compliance date was 22 April 2026. [Summary](https://www.finnegan.com/en/insights/articles/coppas-amended-rule-is-now-in-full-effect-what-operators-need-to-know.html), [rule text](https://www.federalregister.gov/documents/2025/04/22/2025-05904/childrens-online-privacy-protection-rule)
- [ ] It covers personal information collected online from children under 13. VERIFY that nothing leaves the device, nicknames included.
- [ ] If you ever add accounts, sync or analytics, check parental consent, data retention and security duties first.

## GDPR and the UK Children's Code

- [ ] Where consent is used, the age in the UK is 13. [ICO](https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/childrens-information/children-and-the-uk-gdpr/what-are-the-rules-about-an-iss-and-consent) EU countries set their own age (VERIFY each one).
- [ ] VERIFY whether a fully offline app falls under the [Children's Code](https://ico.org.uk/for-organisations/uk-gdpr-guidance-and-resources/childrens-information/childrens-code-guidance-and-resources/age-appropriate-design-a-code-of-practice-for-online-services). Its ideas are good practice either way.
- [x] Parents can delete a profile and everything in it (Settings).

## Before release

- [ ] Privacy policy online. A draft is in `STORE_TEXT.md`
- [ ] Final app id. `com.sheekosheeko.kids` is provisional and cannot change after the first upload
- [ ] Signing key backed up, and never in the repository
- [ ] Written permission from everyone whose voice or story is used
