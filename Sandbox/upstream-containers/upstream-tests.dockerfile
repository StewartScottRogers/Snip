# The two upstreams that publish no binary, csvkit 2.2.0 and duff 0.5.2, beside the .NET SDK global.json
# pins, so their differential tests run them as ordinary child processes (BL-513).
# Test-CsvkitAndDuff.ps1 builds this image and runs the tests in it.
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS sdk

FROM python:3.14.11-trixie
RUN apt-get update \
    && apt-get install -y --no-install-recommends gettext locales \
    && rm -rf /var/lib/apt/lists/*
# csvstat and csvlook format numbers by the locale; the port gives en_US's answer (ADR-0163).
RUN sed -i "s/^# *en_US.UTF-8/en_US.UTF-8/" /etc/locale.gen && locale-gen
ENV LANG=en_US.UTF-8

COPY csvkit-requirements.txt /tmp/
RUN python -m venv /opt/csvkit \
    && /opt/csvkit/bin/pip install --no-cache-dir --no-deps --disable-pip-version-check -r /tmp/csvkit-requirements.txt \
    && /opt/csvkit/bin/pip check

# The commit tag 0.5.2 names. duff's repository holds no configure script, so autoreconf makes one.
RUN mkdir /tmp/duff && cd /tmp/duff \
    && curl -sSfL -o duff.tar.gz https://codeload.github.com/elmindreda/duff/tar.gz/ff601d1df493b381168c417f08af9c2a91ab3870 \
    && echo 'bdc8c6010585ef262e2c8684a51eb5e971dc66149b9c092bd8c203ef73cf9b1e  duff.tar.gz' | sha256sum -c - \
    && tar xzf duff.tar.gz --strip-components=1 \
    && mkdir build-aux && cp /usr/share/gettext/config.rpath build-aux/ && cp /usr/share/gettext/ABOUT-NLS . && cp -n /usr/share/gettext/po/* po/ \
    && autoreconf -fi && ./configure --prefix=/opt/duff && make && make install \
    && rm -rf /tmp/duff

COPY --from=sdk /usr/share/dotnet /usr/share/dotnet
RUN ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
COPY --chmod=755 duff-as-typed.sh /opt/upstreams/duff
ENV PATH="/opt/upstreams:/opt/csvkit/bin:$PATH"
COPY run-differential-tests.sh /run-differential-tests.sh
ENTRYPOINT ["bash", "/run-differential-tests.sh"]
