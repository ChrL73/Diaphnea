# SPDX-FileCopyrightText: 2026-2027 Christophe LEFEBVRE
# SPDX-License-Identifier: AGPL-3.0-only

CXX := g++
ASAN ?= 0

ifeq ($(ASAN),1)
    CXXFLAGS := -std=c++20 -O1 -g -Wall -pthread -fsanitize=address -fno-omit-frame-pointer
    OBJ_DIR := obj/MapServerAsan
    BIN_DIR := bin/asan
else
    CXXFLAGS := -std=c++20 -O2 -Wall -pthread
    OBJ_DIR := obj/MapServer
    BIN_DIR := bin
endif

CPPFLAGS := $(shell pkg-config --cflags freetype2 libpng) \
            -isystem src/MapServer/ThirdParty/png++-0.2.10
LDLIBS := $(shell pkg-config --libs freetype2 libpng)

PROCESSING_DIR := src/MapDataProcessing
PROCESSING_BUILD_DIR := $(PROCESSING_DIR)/bin/Release/net10.0

SERVER_DIR := src/MapServer
GENERATED_DIR := generated/cpp

SERVER_SOURCES := $(wildcard $(SERVER_DIR)/*.cpp \
                             $(SERVER_DIR)/Data/*.cpp \
                             $(SERVER_DIR)/Requests/*.cpp \
                             $(SERVER_DIR)/TextDisplayer/*.cpp)

FRANCE_SOURCES := $(wildcard $(GENERATED_DIR)/_France/*.cpp)
GABON_SOURCES := $(wildcard $(GENERATED_DIR)/_Gabon/*.cpp)

SERVER_OBJECTS := $(addprefix $(OBJ_DIR)/,$(SERVER_SOURCES:.cpp=.o))
FRANCE_OBJECTS := $(addprefix $(OBJ_DIR)/,$(FRANCE_SOURCES:.cpp=.o))
GABON_OBJECTS := $(addprefix $(OBJ_DIR)/,$(GABON_SOURCES:.cpp=.o))

.PHONY: all generate servers servers-asan test

all: generate
	$(MAKE) servers

generate:
	dotnet build $(PROCESSING_DIR)/MapDataProcessing.csproj -c Release
	cd $(PROCESSING_BUILD_DIR) && dotnet MapDataProcessing.dll \
	    ../../../../../data/MapData_France.xml \
	    ../../../../../data/MapData_Gabon.xml

servers: $(BIN_DIR)/MapServer_France $(BIN_DIR)/MapServer_Gabon

servers-asan:
	$(MAKE) ASAN=1 servers
	
test:
	$(MAKE) ASAN=1 bin/asan/MapServer_France
	MAPSERVER_ASAN=1 ASAN_OPTIONS=detect_leaks=1:halt_on_error=1 dotnet test tests/MapServer.Tests
	
$(BIN_DIR)/MapServer_France: $(SERVER_OBJECTS) $(FRANCE_OBJECTS)
	mkdir -p $(BIN_DIR)
	$(CXX) $(CXXFLAGS) $^ -o $@ $(LDLIBS)

$(BIN_DIR)/MapServer_Gabon: $(SERVER_OBJECTS) $(GABON_OBJECTS)
	mkdir -p $(BIN_DIR)
	$(CXX) $(CXXFLAGS) $^ -o $@ $(LDLIBS)

$(OBJ_DIR)/%.o: %.cpp
	mkdir -p $(dir $@)
	$(CXX) $(CPPFLAGS) $(CXXFLAGS) -MMD -MP -c $< -o $@

-include $(SERVER_OBJECTS:.o=.d)
-include $(FRANCE_OBJECTS:.o=.d)
-include $(GABON_OBJECTS:.o=.d)