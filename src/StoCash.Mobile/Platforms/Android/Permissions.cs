using Android.App;

// Android permissions as assembly attributes rather than a manifest file: the
// generated AndroidManifest.xml picks these up, so nothing about the app is
// described in XML that could instead be described in C#.
//
// INTERNET is added automatically for debug builds and not for release ones,
// which is exactly the kind of difference that ships broken.
[assembly: UsesPermission(Android.Manifest.Permission.Internet)]
[assembly: UsesPermission(Android.Manifest.Permission.Vibrate)]
