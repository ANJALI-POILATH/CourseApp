describe('UserController', function () {
    var $httpBackend, $controller;
    var users = [{ userId: 1, name: 'Asha', designation: 'Student', dateOfBirth: '2000-01-01T00:00:00' }];

    beforeEach(module('courseApp'));

    beforeEach(inject(function (_$httpBackend_, _$controller_) {
        $httpBackend = _$httpBackend_;
        $controller = _$controller_;
        $httpBackend.whenGET(/views\/.*/).respond(200, '');
    }));

    it('lists teachers and students', function () {
        $httpBackend.expectGET('api/users').respond(200, users);

        var vm = $controller('UserController');
        $httpBackend.flush();

        expect(vm.users).toEqual(users);
    });

    it('shows an error when access is refused', function () {
        $httpBackend.expectGET('api/users').respond(403);

        var vm = $controller('UserController');
        $httpBackend.flush();

        expect(vm.error).toBe('You do not have permission to do that.');
    });
});
