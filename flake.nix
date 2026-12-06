{
  description = "Godot Mono & .NET 10 FHS Development Environment";

  inputs = {
    nixpkgs.url = "github:NixOS/nixpkgs/nixos-unstable";
  };

  outputs = { self, nixpkgs }:
    let
      system = "x86_64-linux";
      pkgs = import nixpkgs {
        inherit system;
        config.allowUnfree = true;
      };

      godotCode = pkgs.writeShellScriptBin "godot-code" ''
        export DOTNET_ROOT="${pkgs.dotnet-sdk_10}/share/dotnet"
        export PATH="${pkgs.dotnet-sdk_10}/bin:$DOTNET_ROOT:$PATH"
        unset LD_LIBRARY_PATH
        exec code "$@"
      '';

      fhsEnv = pkgs.buildFHSEnv {
        name = "dotnet-fhs-shell";
        targetPkgs = pkgs: with pkgs; [
          (godot-mono.overrideAttrs { dotnet-sdk = dotnet-sdk_10; })
          dotnet-sdk_10
          godotCode

          # .NET runtime dependencies
          icu
          zlib
          openssl
          stdenv.cc.cc.lib

          # Graphics & Wayland runtime dependencies
          mesa
          vulkan-loader
          libGL
          wayland
          libxkbcommon
        ];

        profile = ''
          export DOTNET_ROOT="${pkgs.dotnet-sdk_10}/share/dotnet"
          export PATH="$DOTNET_ROOT:$PATH"
        '';

        runScript = "bash";
      };
    in
    {
      devShells.${system}.default = fhsEnv.env;
    };
}
