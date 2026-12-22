#!/bin/bash
# duff names itself in getopt's messages by the path it was started with. The differential harness starts it by
# its full path; this gives it the name it has when it is typed, which is what snip prints.
exec -a duff /opt/duff/bin/duff "$@"
