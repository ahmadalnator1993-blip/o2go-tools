package com.techevo.momnext;

/**
 * The share button's FileProvider (Runtime/ShareKit.cs, Editor/ShareAndroid.cs): a class of its own, so its manifest
 * entry never clashes with another library's androidx FileProvider. It only serves the app's cache folders
 * (res/xml/momshare_paths.xml), read-only, to the app the player picks in the share sheet.
 */
public class MomShareProvider extends androidx.core.content.FileProvider {
}
