# SuperMTP

Background MTP transfer manager for Windows.
Prevents device busy errors when sending files to Android phones.

## Problem
Windows 10 opens a new MTP session per file.
Android allows only 1 session at a time.
Result: sending 5 files causes 4 to fail.

## Solution
SuperMTP keeps ONE session open and queues everything through it.

## Features
- System tray icon
- Right-click Send To menu integration
- Drag and drop files onto transfer window
- Queue shows all transfers
- Starts with Windows automatically

## Build
Push code to GitHub.
GitHub Actions builds the exe automatically.
Download from Releases tab.
