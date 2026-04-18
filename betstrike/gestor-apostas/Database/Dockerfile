FROM mcr.microsoft.com/mssql/server:2022-latest

USER root
WORKDIR /usr/config

COPY . /usr/config

RUN chmod +x /usr/config/entrypoint.sh

CMD ["/bin/bash", "/usr/config/entrypoint.sh"]