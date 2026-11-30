FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ProjectChveniTema/ProjectChveniTema.csproj ProjectChveniTema/
RUN dotnet restore ProjectChveniTema/ProjectChveniTema.csproj
COPY . .
RUN dotnet publish ProjectChveniTema/ProjectChveniTema.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "ProjectChveniTema.dll"]
