package com.ahmad.fitpost;

/** App-specific native features exposed to the page as window.AppX. Default: none. Apps may ship their own Extras.java. */
class Extras {
    final MainActivity a;
    Extras(MainActivity a) { this.a = a; }
    void onPermissions(int code, String[] p, int[] r) { }
}
