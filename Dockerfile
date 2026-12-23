# The server alone: no window, no graphics card, no game files
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src
COPY fps-multijoueur-raylib/DeadOpsArcade3D.csproj .
RUN dotnet restore -a $TARGETARCH
COPY fps-multijoueur-raylib/ .
RUN dotnet publish --no-restore -c Release -a $TARGETARCH --self-contained false -p:DebugType=none -o /app

# This image has no shell, and does not run as root
FROM mcr.microsoft.com/dotnet/runtime:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /app .
# 3855: the game, TCP for the events and UDP for the movements. 3856: the list of games in the launcher
EXPOSE 3855/tcp 3855/udp 3856/udp
# What follows the name of the image is the name of the game
ENTRYPOINT ["dotnet", "DeadOpsArcade3D.dll", "--server"]
