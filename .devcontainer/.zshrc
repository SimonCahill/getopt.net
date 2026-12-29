# Use the image's pinned Oh My Zsh checkout for every interactive shell.
export ZSH="$HOME/.oh-my-zsh"

# Load Git prompt support and .NET CLI aliases/completion before rendering the requested theme.
ZSH_THEME="jispwoso"
plugins=(git dotnet)

# Update the pinned Oh My Zsh revision in Dockerfile when rebuilding the image.
zstyle ':omz:update' mode disabled

# Initialize completion, plugins and the theme after all configuration values have been set.
source "$ZSH/oh-my-zsh.sh"
