# WSLC-Examples

Examples for running containerized applications with Windows Subsystem for Linux Containers (WSLC) and CsLinux.

- [WireMock.Net WSLC](WireMock.Net_WSLC/Program.cs): runs WireMock.Net in a WSLC container.
- [WireMock.Net CsLinux](WireMock.Net_CsLinux/Program.cs): runs WireMock.Net as a Linux ARM64 container inside the .NET process with CsLinux.

The CsLinux sample targets .NET 11 and publishes WireMock.Net on `http://localhost:9091`. The first run downloads and converts the container image; CsLinux runs Linux ARM64 images and does not require WSL or a container daemon.
