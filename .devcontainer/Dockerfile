FROM mcr.microsoft.com/devcontainers/base:ubuntu-22.04

# Install the official Unity Hub package and a browser for its sign-in flow.
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends ca-certificates curl gnupg dbus-x11 xdg-utils libsecret-1-0 \
    && install -d -m 0755 /etc/apt/keyrings \
    && curl -fsSL https://hub.unity3d.com/linux/keys/public | gpg --dearmor -o /etc/apt/keyrings/unityhub.gpg \
    && chmod 0644 /etc/apt/keyrings/unityhub.gpg \
    && printf '%s\n' 'deb [arch=amd64 signed-by=/etc/apt/keyrings/unityhub.gpg] https://hub.unity3d.com/linux/repos/deb stable main' > /etc/apt/sources.list.d/unityhub.list \
    && curl -fSL https://dl.google.com/linux/direct/google-chrome-stable_current_amd64.deb -o /tmp/google-chrome.deb \
    && apt-get update \
    && DEBIAN_FRONTEND=noninteractive apt-get install -y unityhub /tmp/google-chrome.deb \
    && rm -f /tmp/google-chrome.deb \
    && apt-get clean && rm -rf /var/lib/apt/lists/*
