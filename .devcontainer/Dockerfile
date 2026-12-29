# The SDK compiles both library targets; net46 reference assemblies are restored by NuGet.
# Only .NET 8 applications execute in this Alpine environment.
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine

# Pin shell customization independently of the floating .NET 8 servicing image.
ARG OH_MY_ZSH_COMMIT=083c339e0622bfc144b66ebf1a2e8dbe7d2ada0d

# shadow supports Dev Containers' host-UID adjustment; sudo allows interactive package installation.
# OpenSSH reads the host configuration mounted at the prepared .ssh directory at container startup.
RUN apk add --no-cache \
        bash \
        ca-certificates \
        curl \
        git \
        icu-data-full \
        icu-libs \
        openssh-client \
        procps \
        shadow \
        sudo \
        zsh \
    && addgroup -g 1000 vscode \
    && adduser -D -u 1000 -G vscode -s /bin/zsh vscode \
    && printf 'vscode ALL=(ALL) NOPASSWD:ALL\n' > /etc/sudoers.d/vscode \
    && chmod 0440 /etc/sudoers.d/vscode \
    && mkdir -p /home/vscode/.ssh \
    && chmod 0700 /home/vscode/.ssh \
    && chown vscode:vscode /home/vscode/.ssh

# The parser and its tests use named cultures, which need ICU on Alpine.
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    SHELL=/bin/zsh

# Own shell state and restored packages as the same non-root user used by the editor.
USER vscode
WORKDIR /home/vscode

# Fetch only the pinned revision; avoid running an interactive installer during the image build.
RUN git init /home/vscode/.oh-my-zsh \
    && git -C /home/vscode/.oh-my-zsh remote add origin https://github.com/ohmyzsh/ohmyzsh.git \
    && git -C /home/vscode/.oh-my-zsh fetch --depth 1 origin "${OH_MY_ZSH_COMMIT}" \
    && git -C /home/vscode/.oh-my-zsh checkout --detach FETCH_HEAD \
    && test -f /home/vscode/.oh-my-zsh/themes/jispwoso.zsh-theme

# Keep theme and plugin selection in a reviewable file instead of modifying an installer template.
COPY --chown=vscode:vscode .zshrc /home/vscode/.zshrc

# Keep the container available for editor sessions; lifecycle commands restore the mounted workspace.
CMD ["sleep", "infinity"]
