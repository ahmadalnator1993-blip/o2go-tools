#!/bin/bash
# Prints "test" while the build still uses Google's sample AdMob ids, "real" once Ahmad's iPhone ids are in.
# The workflow uploads to App Store Connect only when this prints "real", so a store build never ships test ads.
cd "$(dirname "$0")/.."
if grep -q "ca-app-pub-3940256099942544" project.yml; then echo test; else echo real; fi
